using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;


namespace SpruceBeetle.Create
{
    // Reads a top-down photo of a board butted into a framing square on a dark floor.
    // SquareInches is the length of the long leg that is actually visible, from the corner to the last mark in frame.
    public class BoardMeasure
    {
        public bool Ok;
        public string Message;
        public double InchesPerPixel;
        public double PlanWidth;
        public double PlanHeight;
        public PointF[] Corners;
        // Set when printed markers were found. Each is a 3x3 image-to-inch mapping on the board's plane.
        public double[][] Mappings;
        public int MarkerCount;
        // How many of the board's four edges were fitted on the full photo (the rest come from the rough mask).
        public int FittedEdges;
        // Sides moved onto the board's widest extent on the full photo.
        public int SharpenedSides;
        // Board top is closer to the camera than the mat. PlanSize multiplies by this so the reading
        // is the top face, not the larger projection on the marker plane. 1 means no correction.
        public double HeightScale = 1;
        public double CameraHeight;


        public static BoardMeasure FromBitmap(Bitmap source, double squareInches)
        {
            return FromBitmap(source, squareInches, null);
        }


        // Pick, when set, is a point on the wanted board in photo pixels. Without it the board is the piece of
        // wood nearest the middle of the markers, leaving out wood that a marker sits on.
        public static BoardMeasure FromBitmap(Bitmap source, double squareInches, PointF? pick)
        {
            return FromBitmap(source, squareInches, pick, 0);
        }


        public static BoardMeasure FromBitmap(Bitmap source, double squareInches, PointF? pick, double thickness)
        {
            return FromBitmap(source, squareInches, pick, thickness, null);
        }


        // intrinsics (fx, fy, cx, cy) describe a frame that was already undistorted with a calibrated lens model.
        public static BoardMeasure FromBitmap(Bitmap source, double squareInches, PointF? pick, double thickness,
            double[] intrinsics)
        {
            BoardMeasure result = new BoardMeasure();
            result.Corners = new PointF[4];
            if (source == null)
            {
                result.Message = "No image.";
                return result;
            }

            double[][] mappings;
            PointF[][] quads;
            int[] markerIds;
            double markerFit;
            bool onMat;
            string markerError;
            bool markers = MarkerScale.Find(source, out mappings, out quads, out markerIds, out markerFit, out onMat, out markerError);

            if (!markers && squareInches <= 0)
            {
                result.Message = "No markers found. Set Square to the inches of the long leg visible in the frame.";
                return result;
            }

            const int maxWidth = 700;
            double scale = source.Width > maxWidth ? (double)maxWidth / source.Width : 1.0;
            int w = Math.Max(1, (int)Math.Round(source.Width * scale));
            int h = Math.Max(1, (int)Math.Round(source.Height * scale));

            using (Bitmap small = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                    g.DrawImage(source, 0, 0, w, h);
                }

                byte[] rgb = ReadRgb(small);
                bool[] white = new bool[w * h];
                byte[] lum = new byte[w * h];

                for (int i = 0; i < w * h; i++)
                {
                    int r = rgb[i * 3];
                    int gch = rgb[i * 3 + 1];
                    int b = rgb[i * 3 + 2];
                    lum[i] = (byte)((r * 299 + gch * 587 + b * 114) / 1000);
                    white[i] = r > 200 && gch > 200 && b > 200 && Math.Abs(r - gch) < 30 && Math.Abs(gch - b) < 30;
                }

                Dilate(white, w, h);

                // Each marker and a rim around it, in small-image pixels. Never wood, and left out of the threshold.
                bool[] markerZone = new bool[w * h];
                List<PointF[]> zones = new List<PointF[]>();
                PointF seed = new PointF(w / 2f, h / 2f);
                if (markers)
                {
                    float sx = 0;
                    float sy = 0;
                    foreach (PointF[] quad in quads)
                    {
                        PointF[] zone = Grow(quad, scale, 1.4);
                        zones.Add(zone);
                        FillQuad(markerZone, w, h, zone);
                        PointF c = Centre(zone);
                        sx += c.X;
                        sy += c.Y;
                    }

                    seed = new PointF(sx / quads.Length, sy / quads.Length);
                }

                // White calibration mat: markers sit on a bright sheet, and the board is darker orange on that
                // sheet. The old path assumes wood is brighter than a dark floor, which cuts the board in half
                // or misses it on a mat.
                bool mat = markers && WhiteMat(white, markerZone, w, h, seed);

                // Wood is brighter than the floor, but how bright depends on the light and the camera. Split this
                // picture's brightness into floor and not-floor, then tell paper from pine by colour: paper is
                // nearly grey, pine is orange for its brightness.
                int[] brightness = new int[w * h];
                bool[] counted = new bool[w * h];
                for (int i = 0; i < brightness.Length; i++)
                {
                    brightness[i] = lum[i];
                    counted[i] = !white[i] && !markerZone[i];
                }

                double separation;
                double brightShare;
                int threshold = OtsuThreshold(brightness, 256, counted, out separation, out brightShare);
                bool adaptive = !mat && separation >= 25;

                // On a mat, only look for wood between the markers so lit concrete outside the sheet is ignored.
                bool[] arena = new bool[w * h];
                if (mat)
                    FillArena(arena, w, h, zones);

                bool[] paper = new bool[w * h];
                bool[] wood = new bool[w * h];
                for (int i = 0; i < wood.Length; i++)
                {
                    int r = rgb[i * 3];
                    int gch = rgb[i * 3 + 1];
                    int b = rgb[i * 3 + 2];
                    int yellow = r - b;
                    int sat = Math.Max(r, Math.Max(gch, b)) - Math.Min(r, Math.Min(gch, b));
                    bool bright = adaptive && lum[i] >= threshold;
                    bool orange = yellow >= 0.25 * lum[i] || (mat && yellow >= 25);
                    paper[i] = white[i] || markerZone[i] || (!mat && bright && !orange);
                    // The fixed test: pale pine in a well-lit phone photo, on concrete that is darker and less yellow.
                    bool pine = r > 190 && gch > 165 && b > 130 && yellow > 40 && r + 15 > gch && lum[i] > 160;
                    // Mat path: strong orange on the sheet. Soft fades past the real edge are weaker orange;
                    // a second pass then drops shadow that still matched the board's colour.
                    bool matWood = mat && orange && r + 15 > gch && lum[i] > 70 && lum[i] < 220
                        && yellow >= 55 && sat >= 55
                        && (arena[i] || !AnyArena(arena));
                    wood[i] = !paper[i] && (pine || (bright && orange && r + 15 > gch) || matWood);
                }

                int[] labels = new int[wood.Length];
                List<int> areas = Label(wood, w, h, labels);

                bool[] spacer = new bool[areas.Count];
                if (markers)
                    MarkSpacers(paper, labels, w, h, zones, spacer);

                int chosen;
                bool onlySpacers = false;
                if (pick.HasValue)
                {
                    chosen = LabelNear(labels, w, h, pick.Value.X * scale, pick.Value.Y * scale, 15);
                    if (chosen == 0)
                    {
                        result.Message = "No wood where you clicked. Click on the board itself.";
                        return result;
                    }
                }
                else
                {
                    chosen = PickBoard(labels, areas, spacer, w, markers ? (PointF?)seed : null, out onlySpacers);
                    if (chosen == 0)
                    {
                        result.Message = markers
                            ? "No board found. Keep the board apart from the marker sheets, or click on it."
                            : "No board found. Use a dark floor and keep the square in frame.";
                        return result;
                    }
                }

                bool[] member = JoinPieces(labels, areas, chosen, spacer, paper, w, h);

                // A lit patch of floor can pass the threshold and run into the board. Pine is brighter and more
                // orange than that floor, so if the piece splits cleanly into two groups on brightness plus
                // orange, keep the board's group. A plain board with grain does not split this cleanly.
                if (!mat)
                {
                    int[] score = new int[w * h];
                    for (int i = 0; i < score.Length; i++)
                        score[i] = Math.Max(0, Math.Min(511, lum[i] + rgb[i * 3] - rgb[i * 3 + 2]));
                    for (int round = 0; round < 2; round++)
                    {
                        double split;
                        double share;
                        int cut = OtsuThreshold(score, 512, member, out split, out share);
                        if (split < 40 || share < 0.1 || share > 0.9)
                            break;

                        bool[] upper = new bool[member.Length];
                        for (int i = 0; i < member.Length; i++)
                            upper[i] = member[i] && score[i] >= cut;
                        int[] upperLabels = new int[member.Length];
                        List<int> upperAreas = Label(upper, w, h, upperLabels);
                        bool[] none = new bool[upperAreas.Count];
                        bool unused;
                        int core = pick.HasValue
                            ? LabelNear(upperLabels, w, h, pick.Value.X * scale, pick.Value.Y * scale, 15)
                            : PickBoard(upperLabels, upperAreas, none, w, markers ? (PointF?)seed : null, out unused);
                        if (core == 0 || upperAreas[core] < 80)
                            break;
                        member = JoinPieces(upperLabels, upperAreas, core, none, paper, w, h);
                    }
                }
                else
                {
                    // Soft warm shadows on the white sheet are almost as orange as the board, so saturation
                    // alone cannot cut them. Pixels near the middle of the board share a tight colour; the
                    // shadow sits farther away in RGB. Keep that core, then grow one pixel back into the
                    // original blob so the real edge is not shaved off.
                    member = KeepMatBoardCore(member, rgb, paper, w, h, pick, markers ? (PointF?)seed : null, scale);
                }

                string note = pick.HasValue
                    ? " Clicked board."
                    : onlySpacers ? " Every piece of wood touches a marker sheet. Click the board if this is the wrong one." : "";
                if (mat && !pick.HasValue && note.Length == 0)
                    note = " White mat.";

                int minX = w;
                int minY = h;
                int maxX = -1;
                int maxY = -1;
                int woodCount = 0;
                for (int i = 0; i < member.Length; i++)
                {
                    if (!member[i])
                        continue;
                    int x = i % w;
                    int y = i / w;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                    woodCount++;
                }

                if (woodCount < 80)
                {
                    result.Message = "No board found. Use a dark floor and keep the square in frame.";
                    return result;
                }

                if (markers)
                {
                    // Every wood pixel in the board, as pixel corners in full-size image coordinates.
                    double toFull = 1.0 / scale;
                    List<PointF> points = new List<PointF>();
                    for (int i = 0; i < member.Length; i++)
                    {
                        if (!member[i])
                            continue;
                        int px = i % w;
                        int py = i / w;
                        bool edge = px == 0 || py == 0 || px == w - 1 || py == h - 1
                            || !member[i - 1] || !member[i + 1] || !member[i - w] || !member[i + w];
                        if (!edge)
                            continue;
                        points.Add(new PointF((float)(px * toFull), (float)(py * toFull)));
                        points.Add(new PointF((float)((px + 1) * toFull), (float)(py * toFull)));
                        points.Add(new PointF((float)(px * toFull), (float)((py + 1) * toFull)));
                        points.Add(new PointF((float)((px + 1) * toFull), (float)((py + 1) * toFull)));
                    }

                    PointF[] box = MarkerScale.BoxAround(points);
                    if (box == null)
                    {
                        result.Message = "No board found. Use a dark floor and keep the markers in frame.";
                        return result;
                    }

                    // The rough box sits on the small image's pixels. Look a few of them either side for the real edge.
                    // On a white mat the soft shadow makes that box too big, so search farther and prefer the
                    // strongest wood-to-paper step (the real edge) over the weak fade at the shadow tip.
                    int fitted;
                    double search = Math.Max(8.0, (mat ? 12.0 : 4.0) * toFull);
                    PointF[] rough = box;
                    box = MarkerScale.FitEdges(source, box, search, out fitted, mat);
                    if (fitted > 0 && !Tightens(rough, box))
                    {
                        box = rough;
                        fitted = 0;
                    }

                    int sharpened;
                    box = MarkerScale.RefineEnvelope(source, box, Math.Max(6.0, 1.5 * toFull + 3), out sharpened);
                    result.SharpenedSides = sharpened;

                    result.Mappings = mappings;
                    result.MarkerCount = quads.Length;
                    result.FittedEdges = fitted;
                    result.Corners = box;
                    result.CameraHeight = MarkerScale.CameraHeightInches(source, markerIds, quads, intrinsics);
                    if (thickness > 0 && result.CameraHeight > thickness + 1)
                        result.HeightScale = (result.CameraHeight - thickness) / result.CameraHeight;
                    result.PlanSize(box, out result.PlanWidth, out result.PlanHeight);
                    result.Ok = true;
                    result.InchesPerPixel = 0;
                    string markerText = onMat
                        ? quads.Length + " markers on the mat layout, off by " + markerFit.ToString("0.000") + " in. "
                        : quads.Length == 1
                        ? "1 marker. "
                        : mappings.Length == 1
                            ? quads.Length + " markers, off square by " + markerFit.ToString("0.000") + " in. "
                            : quads.Length + " markers disagree, so each was used alone. ";
                    string heightText = result.HeightScale < 0.999
                        ? " Top face, camera " + result.CameraHeight.ToString("0.0") + " in up."
                        : "";
                    result.Message = markerText
                        + Math.Min(result.PlanWidth, result.PlanHeight).ToString("0.00") + " in by "
                        + Math.Max(result.PlanWidth, result.PlanHeight).ToString("0.00") + " in. "
                        + (result.SharpenedSides > 0
                            ? result.SharpenedSides + " of 4 sides sharpened at full resolution."
                            : fitted == 4 ? "All 4 edges fitted." : fitted + " of 4 edges fitted, the rest are rough.")
                        + heightText
                        + note;
                    return result;
                }

                int armPixels;
                int armX;
                int armY;
                bool armHorizontal;
                if (!LongestWhiteRun(white, w, h, out armPixels, out armX, out armY, out armHorizontal) || armPixels < 20)
                {
                    result.Message = (markerError == null
                        ? "No markers found and the square is not visible. Keep the markers in frame."
                        : "OpenCV could not start (" + markerError + "). The square is not visible.");
                    return result;
                }

                double pixelsPerInch = armPixels / squareInches;
                double tick = InchTick(lum, white, w, armX, armY, armPixels, armHorizontal);
                if (tick > 4 && Math.Abs(tick - pixelsPerInch) / pixelsPerInch < 0.35)
                    pixelsPerInch = tick;

                if (pixelsPerInch < 0.5)
                {
                    result.Message = "The scale is too coarse. Move the camera closer, or set Square to the leg you can see.";
                    return result;
                }

                double fullScale = 1.0 / scale;
                float x0 = (float)(minX * fullScale);
                float y0 = (float)(minY * fullScale);
                float x1 = (float)((maxX + 1) * fullScale);
                float y1 = (float)((maxY + 1) * fullScale);

                result.Ok = true;
                result.InchesPerPixel = scale / pixelsPerInch;
                result.PlanWidth = (maxX - minX + 1) / pixelsPerInch;
                result.PlanHeight = (maxY - minY + 1) / pixelsPerInch;
                result.Corners = new[]
                {
                    new PointF(x0, y0),
                    new PointF(x1, y0),
                    new PointF(x1, y1),
                    new PointF(x0, y1)
                };
                result.Message = result.PlanWidth.ToString("0.00") + " in by " + result.PlanHeight.ToString("0.00") + " in. "
                    + (markerError == null
                        ? "No markers found, so the square was used."
                        : "OpenCV failed (" + markerError + "), so the square was used.")
                    + note;
                return result;
            }
        }


        // Edge lengths of the four corners, in inches. With markers each one gives its own answer for the
        // board's plane, and the middle value is used. Without markers the framing-square scale applies.
        public void PlanSize(PointF[] corners, out double planA, out double planB)
        {
            if (Mappings == null || Mappings.Length == 0)
            {
                planA = Distance(corners[0], corners[1]) * InchesPerPixel;
                planB = Distance(corners[1], corners[2]) * InchesPerPixel;
                return;
            }

            double[] a = new double[Mappings.Length];
            double[] b = new double[Mappings.Length];
            for (int i = 0; i < Mappings.Length; i++)
            {
                PointF p0 = MarkerScale.Map(Mappings[i], corners[0]);
                PointF p1 = MarkerScale.Map(Mappings[i], corners[1]);
                PointF p2 = MarkerScale.Map(Mappings[i], corners[2]);
                a[i] = Distance(p0, p1);
                b[i] = Distance(p1, p2);
            }

            planA = Median(a) * HeightScale;
            planB = Median(b) * HeightScale;
        }


        static double Median(double[] values)
        {
            Array.Sort(values);
            int n = values.Length;
            if (n % 2 == 1)
                return values[n / 2];
            return 0.5 * (values[n / 2 - 1] + values[n / 2]);
        }


        static double Distance(PointF a, PointF b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }


        // The rough box already encloses every board pixel, so a good edge fit can only pull sides in (off a
        // soft shadow) and keeps a rectangle. On an angled end or a bark edge the fit can lock onto the wrong
        // step: one side jumps out or the corners skew. Then the rough box is the better answer.
        static bool Tightens(PointF[] rough, PointF[] fitted)
        {
            const double Grow = 1.005;
            const double MaxSkewDegrees = 2.0;
            for (int i = 0; i < 4; i++)
            {
                double roughSide = Distance(rough[i], rough[(i + 1) % 4]);
                double fittedSide = Distance(fitted[i], fitted[(i + 1) % 4]);
                if (fittedSide > roughSide * Grow + 2)
                    return false;

                PointF a = fitted[(i + 3) % 4];
                PointF b = fitted[i];
                PointF c = fitted[(i + 1) % 4];
                double ux = a.X - b.X, uy = a.Y - b.Y, vx = c.X - b.X, vy = c.Y - b.Y;
                double cos = (ux * vx + uy * vy) / Math.Max(1e-9, Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy)));
                if (Math.Abs(Math.Acos(Math.Max(-1, Math.Min(1, cos))) * 180 / Math.PI - 90) > MaxSkewDegrees)
                    return false;
            }

            return true;
        }


        static byte[] ReadRgb(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = Math.Abs(data.Stride);
            byte[] raw = new byte[stride * bmp.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, raw, 0, raw.Length);
            bmp.UnlockBits(data);

            byte[] rgb = new byte[bmp.Width * bmp.Height * 3];
            for (int y = 0; y < bmp.Height; y++)
            {
                int row = y * stride;
                int dest = y * bmp.Width * 3;
                for (int x = 0; x < bmp.Width; x++)
                {
                    // GDI+ 24bpp is BGR.
                    rgb[dest + x * 3] = raw[row + x * 3 + 2];
                    rgb[dest + x * 3 + 1] = raw[row + x * 3 + 1];
                    rgb[dest + x * 3 + 2] = raw[row + x * 3];
                }
            }

            return rgb;
        }


        static void DilateInto(bool[] board, bool[] blocked, int w, int h)
        {
            bool[] copy = (bool[])board.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (copy[i] || blocked[i])
                        continue;
                    if (copy[i - 1] || copy[i + 1] || copy[i - w] || copy[i + w])
                        board[i] = true;
                }
            }
        }


        static void Dilate(bool[] mask, int w, int h)
        {
            bool[] copy = (bool[])mask.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (copy[i])
                        continue;
                    if (copy[i - 1] || copy[i + 1] || copy[i - w] || copy[i + w])
                        mask[i] = true;
                }
            }
        }


        // Value that best splits the used pixels into a low and a high group (Otsu's method). Values run from 0 to
        // bins - 1. Separation is how far apart the two groups' averages are, share is the high group's part of
        // the pixels. Pixels at or above the returned value are the high group.
        static int OtsuThreshold(int[] values, int bins, bool[] use, out double separation, out double share)
        {
            separation = 0;
            share = 0;
            long[] histogram = new long[bins];
            long count = 0;
            for (int i = 0; i < values.Length; i++)
            {
                if (!use[i])
                    continue;
                histogram[values[i]]++;
                count++;
            }

            if (count == 0)
                return bins;

            double total = 0;
            for (int t = 0; t < bins; t++)
                total += t * (double)histogram[t];

            double darkSum = 0;
            long darkCount = 0;
            double bestSpread = -1;
            int best = bins - 1;
            for (int t = 0; t < bins; t++)
            {
                darkCount += histogram[t];
                if (darkCount == 0)
                    continue;
                long brightCount = count - darkCount;
                if (brightCount == 0)
                    break;
                darkSum += t * (double)histogram[t];
                double darkMean = darkSum / darkCount;
                double brightMean = (total - darkSum) / brightCount;
                double spread = (double)darkCount * brightCount * (brightMean - darkMean) * (brightMean - darkMean);
                if (spread > bestSpread)
                {
                    bestSpread = spread;
                    best = t;
                    separation = brightMean - darkMean;
                    share = (double)brightCount / count;
                }
            }

            return best + 1;
        }


        // The chosen piece plus any piece across a narrow gap (a pitch streak can split a board), not across
        // paper. Wood that a marker sits on is only joined if the chosen piece is one. Specks are not joined,
        // or the outline can hop across a lit floor from one speck to the next.
        static bool[] JoinPieces(int[] labels, List<int> areas, int chosen, bool[] spacer, bool[] paper, int w, int h)
        {
            bool[] joined = new bool[areas.Count];
            joined[chosen] = true;
            int speck = Math.Max(20, areas[chosen] / 20);
            for (int round = 0; round < 8; round++)
            {
                bool[] grown = new bool[labels.Length];
                for (int i = 0; i < labels.Length; i++)
                    grown[i] = labels[i] != 0 && joined[labels[i]];
                for (int pass = 0; pass < 6; pass++)
                    DilateInto(grown, paper, w, h);

                bool added = false;
                for (int i = 0; i < labels.Length; i++)
                {
                    int l = labels[i];
                    if (l == 0 || joined[l] || !grown[i] || areas[l] < speck || (spacer[l] && !spacer[chosen]))
                        continue;
                    joined[l] = true;
                    added = true;
                }

                if (!added)
                    break;
            }

            bool[] member = new bool[labels.Length];
            for (int i = 0; i < labels.Length; i++)
                member[i] = labels[i] != 0 && joined[labels[i]];
            return member;
        }


        // Paper joined to each marker, flooded out from the marker's rim but kept within two marker widths.
        // Wood within two pixels of that paper has the marker sitting on it, so it is a spacer, not the board.
        static void MarkSpacers(bool[] paper, int[] labels, int w, int h, List<PointF[]> zones, bool[] spacer)
        {
            bool[] sheet = new bool[paper.Length];
            int[] queue = new int[paper.Length];
            foreach (PointF[] zone in zones)
            {
                PointF c = Centre(zone);
                double reach = 0;
                for (int k = 0; k < 4; k++)
                    reach = Math.Max(reach, Distance(zone[k], c));
                reach *= 2;
                int x0 = Math.Max(0, (int)(c.X - reach));
                int x1 = Math.Min(w - 1, (int)(c.X + reach));
                int y0 = Math.Max(0, (int)(c.Y - reach));
                int y1 = Math.Min(h - 1, (int)(c.Y + reach));

                int head = 0;
                int tail = 0;
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = y * w + x;
                        if (paper[i] && !sheet[i] && InQuad(zone, x + 0.5f, y + 0.5f))
                        {
                            sheet[i] = true;
                            queue[tail++] = i;
                        }
                    }
                }

                while (head < tail)
                {
                    int i = queue[head++];
                    int x = i % w;
                    int y = i / w;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                        int ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                        if (nx < x0 || nx > x1 || ny < y0 || ny > y1)
                            continue;
                        int n = ny * w + nx;
                        if (!paper[n] || sheet[n])
                            continue;
                        sheet[n] = true;
                        queue[tail++] = n;
                    }
                }
            }

            for (int i = 0; i < sheet.Length; i++)
            {
                if (!sheet[i])
                    continue;
                int x = i % w;
                int y = i / w;
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                            continue;
                        int l = labels[ny * w + nx];
                        if (l != 0)
                            spacer[l] = true;
                    }
                }
            }
        }


        // On a white mat, drop soft shadow by matching the most orange board pixels (not the bbox middle,
        // which is already contaminated by shadow), then grow one pixel back into the first blob.
        static bool[] KeepMatBoardCore(bool[] member, byte[] rgb, bool[] paper, int w, int h,
            PointF? pick, PointF? seed, double scale)
        {
            int count = 0;
            for (int i = 0; i < member.Length; i++)
            {
                if (member[i])
                    count++;
            }

            if (count < 80)
                return member;

            int[] yellows = new int[count];
            int n = 0;
            for (int i = 0; i < member.Length; i++)
            {
                if (!member[i])
                    continue;
                yellows[n++] = rgb[i * 3] - rgb[i * 3 + 2];
            }

            Array.Sort(yellows);
            int cut = yellows[(int)(0.60 * (yellows.Length - 1))];

            double cr = 0, cg = 0, cb = 0;
            int coreCount = 0;
            for (int i = 0; i < member.Length; i++)
            {
                if (!member[i] || rgb[i * 3] - rgb[i * 3 + 2] < cut)
                    continue;
                cr += rgb[i * 3];
                cg += rgb[i * 3 + 1];
                cb += rgb[i * 3 + 2];
                coreCount++;
            }

            if (coreCount < 40)
                return member;

            cr /= coreCount;
            cg /= coreCount;
            cb /= coreCount;

            double sumVar = 0;
            for (int i = 0; i < member.Length; i++)
            {
                if (!member[i] || rgb[i * 3] - rgb[i * 3 + 2] < cut)
                    continue;
                double dr = rgb[i * 3] - cr;
                double dg = rgb[i * 3 + 1] - cg;
                double db = rgb[i * 3 + 2] - cb;
                sumVar += dr * dr + dg * dg + db * db;
            }

            double sigma = Math.Sqrt(sumVar / coreCount);
            double limit = Math.Max(16.0, Math.Min(22.0, 2.2 * sigma));

            bool[] tight = new bool[member.Length];
            for (int i = 0; i < member.Length; i++)
            {
                if (!member[i])
                    continue;
                double dr = rgb[i * 3] - cr;
                double dg = rgb[i * 3 + 1] - cg;
                double db = rgb[i * 3 + 2] - cb;
                if (dr * dr + dg * dg + db * db <= limit * limit)
                    tight[i] = true;
            }

            int[] labels = new int[tight.Length];
            List<int> areas = Label(tight, w, h, labels);
            bool[] none = new bool[areas.Count];
            bool unused;
            int coreLabel = pick.HasValue
                ? LabelNear(labels, w, h, pick.Value.X * scale, pick.Value.Y * scale, 15)
                : PickBoard(labels, areas, none, w, seed, out unused);
            if (coreLabel == 0 || areas[coreLabel] < 80)
                return member;

            bool[] kept = JoinPieces(labels, areas, coreLabel, none, paper, w, h);
            DilateInto(kept, paper, w, h);
            for (int i = 0; i < kept.Length; i++)
                kept[i] = kept[i] && member[i];
            return kept;
        }


        // True when the space between the markers is mostly paper-white: a calibration mat, not a dark floor.
        static bool WhiteMat(bool[] white, bool[] markerZone, int w, int h, PointF seed)
        {
            int radius = Math.Max(40, Math.Min(w, h) / 5);
            int x0 = Math.Max(0, (int)seed.X - radius);
            int x1 = Math.Min(w - 1, (int)seed.X + radius);
            int y0 = Math.Max(0, (int)seed.Y - radius);
            int y1 = Math.Min(h - 1, (int)seed.Y + radius);
            int total = 0;
            int pale = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * w + x;
                    if (markerZone[i])
                        continue;
                    total++;
                    if (white[i])
                        pale++;
                }
            }

            return total >= 100 && pale >= 0.35 * total;
        }


        // The open rectangle between the four marker zones. Wood outside that frame is floor, not the board.
        static void FillArena(bool[] arena, int w, int h, List<PointF[]> zones)
        {
            if (zones == null || zones.Count < 2)
                return;

            PointF[] centres = new PointF[zones.Count];
            for (int i = 0; i < zones.Count; i++)
                centres[i] = Centre(zones[i]);

            if (centres.Length == 4)
            {
                // Order TL, TR, BR, BL by angle around the middle so FillQuad gets a simple ring.
                PointF mid = Centre(centres);
                Array.Sort(centres, (a, b) =>
                {
                    double aa = Math.Atan2(a.Y - mid.Y, a.X - mid.X);
                    double bb = Math.Atan2(b.Y - mid.Y, b.X - mid.X);
                    return aa.CompareTo(bb);
                });
                FillQuad(arena, w, h, centres);
                return;
            }

            float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
            foreach (PointF c in centres)
            {
                left = Math.Min(left, c.X);
                top = Math.Min(top, c.Y);
                right = Math.Max(right, c.X);
                bottom = Math.Max(bottom, c.Y);
            }

            FillQuad(arena, w, h, new[]
            {
                new PointF(left, top),
                new PointF(right, top),
                new PointF(right, bottom),
                new PointF(left, bottom)
            });
        }


        static bool AnyArena(bool[] arena)
        {
            for (int i = 0; i < arena.Length; i++)
            {
                if (arena[i])
                    return true;
            }

            return false;
        }


        // Without markers, the largest piece of wood. With markers, the piece nearest the middle of them, since
        // they go around the board, among pieces at least 15% the size of the largest. Spacers are left out
        // unless every piece is one.
        static int PickBoard(int[] labels, List<int> areas, bool[] spacer, int w, PointF? seed, out bool onlySpacers)
        {
            onlySpacers = false;
            int largest = 0;
            for (int l = 1; l < areas.Count; l++)
            {
                if (!spacer[l] && areas[l] > largest)
                    largest = areas[l];
            }

            if (largest < 80)
            {
                onlySpacers = true;
                largest = 0;
                for (int l = 1; l < areas.Count; l++)
                    largest = Math.Max(largest, areas[l]);
            }

            if (largest < 80)
                return 0;

            double smallest = Math.Max(80, 0.15 * largest);
            bool[] candidate = new bool[areas.Count];
            for (int l = 1; l < areas.Count; l++)
                candidate[l] = areas[l] >= smallest && (onlySpacers || !spacer[l]);

            int best = 0;
            if (seed == null)
            {
                for (int l = 1; l < areas.Count; l++)
                {
                    if (candidate[l] && (best == 0 || areas[l] > areas[best]))
                        best = l;
                }

                return best;
            }

            double[] nearest = new double[areas.Count];
            for (int l = 0; l < nearest.Length; l++)
                nearest[l] = double.MaxValue;
            PointF s = seed.Value;
            for (int i = 0; i < labels.Length; i++)
            {
                int l = labels[i];
                if (l == 0 || !candidate[l])
                    continue;
                double dx = i % w + 0.5 - s.X;
                double dy = i / w + 0.5 - s.Y;
                double d = dx * dx + dy * dy;
                if (d < nearest[l])
                    nearest[l] = d;
            }

            for (int l = 1; l < areas.Count; l++)
            {
                if (candidate[l] && (best == 0 || nearest[l] < nearest[best]))
                    best = l;
            }

            return best;
        }


        // The piece of wood under the point, or the nearest one within radius pixels.
        static int LabelNear(int[] labels, int w, int h, double x, double y, int radius)
        {
            int cx = (int)x;
            int cy = (int)y;
            int best = 0;
            int bestD = int.MaxValue;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px < 0 || py < 0 || px >= w || py >= h)
                        continue;
                    int l = labels[py * w + px];
                    int d = dx * dx + dy * dy;
                    if (l != 0 && d < bestD)
                    {
                        best = l;
                        bestD = d;
                    }
                }
            }

            return best;
        }


        // A marker's corners in small-image pixels, pushed out from its centre by factor.
        static PointF[] Grow(PointF[] quad, double scale, double factor)
        {
            PointF c = Centre(quad);
            PointF[] grown = new PointF[4];
            for (int k = 0; k < 4; k++)
            {
                double x = c.X + (quad[k].X - c.X) * factor;
                double y = c.Y + (quad[k].Y - c.Y) * factor;
                grown[k] = new PointF((float)(x * scale), (float)(y * scale));
            }

            return grown;
        }


        static PointF Centre(PointF[] quad)
        {
            float x = 0;
            float y = 0;
            foreach (PointF p in quad)
            {
                x += p.X / quad.Length;
                y += p.Y / quad.Length;
            }

            return new PointF(x, y);
        }


        static bool InQuad(PointF[] quad, float x, float y)
        {
            bool positive = false;
            bool negative = false;
            for (int k = 0; k < quad.Length; k++)
            {
                PointF a = quad[k];
                PointF b = quad[(k + 1) % quad.Length];
                double cross = (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);
                if (cross > 0)
                    positive = true;
                else if (cross < 0)
                    negative = true;
            }

            return !(positive && negative);
        }


        static void FillQuad(bool[] mask, int w, int h, PointF[] quad)
        {
            float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
            foreach (PointF p in quad)
            {
                left = Math.Min(left, p.X);
                top = Math.Min(top, p.Y);
                right = Math.Max(right, p.X);
                bottom = Math.Max(bottom, p.Y);
            }

            int x0 = Math.Max(0, (int)Math.Floor(left));
            int x1 = Math.Min(w - 1, (int)Math.Ceiling(right));
            int y0 = Math.Max(0, (int)Math.Floor(top));
            int y1 = Math.Min(h - 1, (int)Math.Ceiling(bottom));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (InQuad(quad, x + 0.5f, y + 0.5f))
                        mask[y * w + x] = true;
                }
            }
        }


        // Labels every separate piece of the mask from 1 up. The list holds each label's pixel count; entry 0 is unused.
        static List<int> Label(bool[] mask, int w, int h, int[] labels)
        {
            List<int> areas = new List<int> { 0 };
            int next = 0;
            int[] qx = new int[mask.Length];
            int[] qy = new int[mask.Length];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int start = y * w + x;
                    if (!mask[start] || labels[start] != 0)
                        continue;

                    next++;
                    int head = 0;
                    int tail = 0;
                    qx[tail] = x;
                    qy[tail] = y;
                    tail++;
                    labels[start] = next;

                    int blob = 0;

                    while (head < tail)
                    {
                        int cx = qx[head];
                        int cy = qy[head];
                        head++;
                        blob++;

                        Try(mask, labels, w, h, qx, qy, ref tail, cx - 1, cy, next);
                        Try(mask, labels, w, h, qx, qy, ref tail, cx + 1, cy, next);
                        Try(mask, labels, w, h, qx, qy, ref tail, cx, cy - 1, next);
                        Try(mask, labels, w, h, qx, qy, ref tail, cx, cy + 1, next);
                    }

                    areas.Add(blob);
                }
            }

            return areas;
        }


        static void Try(bool[] mask, int[] labels, int w, int h, int[] qx, int[] qy, ref int tail, int x, int y, int id)
        {
            if (x < 0 || y < 0 || x >= w || y >= h)
                return;
            int i = y * w + x;
            if (!mask[i] || labels[i] != 0)
                return;
            labels[i] = id;
            qx[tail] = x;
            qy[tail] = y;
            tail++;
        }


        static bool LongestWhiteRun(bool[] white, int w, int h, out int length, out int x, out int y, out bool horizontal)
        {
            length = 0;
            x = 0;
            y = 0;
            horizontal = true;

            for (int row = 0; row < h; row++)
            {
                int first = -1;
                int last = -1;
                int count = 0;
                for (int col = 0; col < w; col++)
                {
                    if (!white[row * w + col])
                        continue;
                    if (first < 0)
                        first = col;
                    last = col;
                    count++;
                }

                // Ticks break the white, so use the first-to-last span on the row that is mostly the ruler.
                int span = last - first;
                if (count > w / 8 && span > length)
                {
                    length = span;
                    x = first;
                    y = row;
                    horizontal = true;
                }
            }

            for (int col = 0; col < w; col++)
            {
                int first = -1;
                int last = -1;
                int count = 0;
                for (int row = 0; row < h; row++)
                {
                    if (!white[row * w + col])
                        continue;
                    if (first < 0)
                        first = row;
                    last = row;
                    count++;
                }

                int span = last - first;
                if (count > h / 8 && span > length)
                {
                    length = span;
                    x = col;
                    y = first;
                    horizontal = false;
                }
            }

            return length > 0;
        }


        // Pixels per inch, from the dark tick marks along the long leg.
        static double InchTick(byte[] lum, bool[] white, int w, int armX, int armY, int armPixels, bool horizontal)
        {
            List<int> gaps = new List<int>();
            int previous = -1;
            bool inDark = false;

            for (int i = 0; i < armPixels; i++)
            {
                int px = horizontal ? armX + i : armX;
                int py = horizontal ? armY : armY + i;
                int idx = py * w + px;
                bool dark = !white[idx] && lum[idx] < 90;
                if (dark && !inDark)
                {
                    if (previous >= 0)
                    {
                        int gap = i - previous;
                        if (gap > 2)
                            gaps.Add(gap);
                    }
                    previous = i;
                    inDark = true;
                }
                else if (!dark)
                {
                    inDark = false;
                }
            }

            if (gaps.Count < 4)
                return 0;

            gaps.Sort();
            double minor = gaps[gaps.Count / 2];
            if (minor < 2)
                return 0;

            // Inch marks are an integer number of the small ticks. Prefer a gap near 8 or 16 times the small one.
            double best = minor;
            double bestScore = 0;
            for (int k = 1; k <= 16; k++)
            {
                double target = minor * k;
                int hits = 0;
                for (int i = 0; i < gaps.Count; i++)
                {
                    if (Math.Abs(gaps[i] - target) <= Math.Max(2.0, target * 0.15))
                        hits++;
                }

                if (hits >= 2 && hits * k > bestScore)
                {
                    bestScore = hits * k;
                    best = target;
                }
            }

            return best;
        }
    }
}
