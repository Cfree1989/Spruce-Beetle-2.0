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


        public static BoardMeasure FromBitmap(Bitmap source, double squareInches)
        {
            BoardMeasure result = new BoardMeasure();
            result.Corners = new PointF[4];
            if (source == null)
            {
                result.Message = "No image.";
                return result;
            }

            double[][] mappings;
            string markerError;
            bool markers = MarkerScale.Find(source, out mappings, out markerError);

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

                bool[] board = new bool[w * h];
                for (int i = 0; i < board.Length; i++)
                {
                    int r = rgb[i * 3];
                    int gch = rgb[i * 3 + 1];
                    int b = rgb[i * 3 + 2];
                    // Pale pine: bright and yellow. The concrete in the shop photos is darker and less yellow.
                    int yellow = r - b;
                    board[i] = !white[i] && r > 190 && gch > 165 && b > 130 && yellow > 40 && r + 15 > gch && lum[i] > 160;
                }

                // A pitch streak can split the board. Bridge a narrow gap, but do not cross the square.
                // The bridge grows into the floor, so the box is the wood pixels inside that blob, not the grown edge.
                bool[] wood = (bool[])board.Clone();
                for (int pass = 0; pass < 6; pass++)
                    DilateInto(board, white, w, h);

                int[] labels = new int[board.Length];
                int blob;
                int area;
                if (!LargestBlob(board, w, h, labels, out blob, out area) || area < 80)
                {
                    result.Message = "No board found. Use a dark floor and keep the square in frame.";
                    return result;
                }

                int minX = w;
                int minY = h;
                int maxX = -1;
                int maxY = -1;
                int woodCount = 0;
                for (int i = 0; i < wood.Length; i++)
                {
                    if (!wood[i] || labels[i] != blob)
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
                    for (int i = 0; i < wood.Length; i++)
                    {
                        if (!wood[i] || labels[i] != blob)
                            continue;
                        int px = i % w;
                        int py = i / w;
                        bool edge = px == 0 || py == 0 || px == w - 1 || py == h - 1
                            || !wood[i - 1] || !wood[i + 1] || !wood[i - w] || !wood[i + w];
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
                    int fitted;
                    box = MarkerScale.FitEdges(source, box, Math.Max(8.0, 4.0 * toFull), out fitted);

                    result.Mappings = mappings;
                    result.MarkerCount = mappings.Length;
                    result.Corners = box;
                    result.PlanSize(box, out result.PlanWidth, out result.PlanHeight);
                    result.Ok = true;
                    result.InchesPerPixel = 0;
                    result.Message = mappings.Length + (mappings.Length == 1 ? " marker. " : " markers. ")
                        + Math.Min(result.PlanWidth, result.PlanHeight).ToString("0.00") + " in by "
                        + Math.Max(result.PlanWidth, result.PlanHeight).ToString("0.00") + " in. "
                        + (fitted == 4 ? "All 4 edges fitted." : fitted + " of 4 edges fitted, the rest are rough.");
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
                        : "OpenCV failed (" + markerError + "), so the square was used.");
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

            planA = Median(a);
            planB = Median(b);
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


        static bool LargestBlob(bool[] mask, int w, int h, int[] labels, out int label, out int area)
        {
            label = 0;
            area = 0;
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

                    if (blob > area)
                    {
                        area = blob;
                        label = next;
                    }
                }
            }

            return label != 0;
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
