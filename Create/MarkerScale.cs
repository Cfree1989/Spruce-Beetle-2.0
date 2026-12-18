using System;
using System.Collections.Generic;
using System.Drawing;
using OpenCvSharp;
using OpenCvSharp.Aruco;


namespace SpruceBeetle.Create
{
    // Finds the printed ArUco markers (4x4, IDs 0 to 3, Documentation/Markers) and turns each one into a
    // pixel-to-inch mapping for the plane it lies on. The markers must sit at the height of the board's top face.
    public static class MarkerScale
    {
        public const double MarkerInches = 2.0;
        const int MaxDetectWidth = 1600;


        // 3x3 image-to-inch mappings for the plane the markers lie on, rows stored row by row. With two or more
        // markers this is one mapping fitted to all of them; with one marker it is that marker's own.
        // Quads are the markers' four corners in photo pixels. Fit is how far, in inches, the markers' corners
        // sit from perfect 2 in squares under the shared mapping (0 for one marker).
        public static bool Find(Bitmap source, out double[][] mappings, out PointF[][] quads, out double fit, out string error)
        {
            int[] ids;
            return Find(source, out mappings, out quads, out ids, out fit, out error);
        }


        public static bool Find(Bitmap source, out double[][] mappings, out PointF[][] quads, out int[] markerIds,
            out double fit, out string error)
        {
            bool onMat;
            return Find(source, out mappings, out quads, out markerIds, out fit, out onMat, out error);
        }


        // onMat is true when the mapping came from the printed mat layout (markers at known places), which
        // sets the scale from the whole 27.5 x 17.5 in span instead of each 2 in square.
        public static bool Find(Bitmap source, out double[][] mappings, out PointF[][] quads, out int[] markerIds,
            out double fit, out bool onMat, out string error)
        {
            onMat = false;
            mappings = null;
            quads = null;
            markerIds = null;
            fit = 0;
            error = null;
            if (source == null)
                return false;

            string loadError = PreloadNative();
            if (loadError != null)
            {
                error = loadError;
                return false;
            }

            try
            {
                double shrink = source.Width > MaxDetectWidth ? (double)MaxDetectWidth / source.Width : 1.0;
                int dw = Math.Max(1, (int)Math.Round(source.Width * shrink));
                int dh = Math.Max(1, (int)Math.Round(source.Height * shrink));
                byte[] pixels = GrayPixels(source, dw, dh);
                using (Mat detect = new Mat(dh, dw, MatType.CV_8UC1, pixels))
                {
                    Mat small = null;
                    try
                    {
                        DetectorParameters parameters = new DetectorParameters();
                        parameters.CornerRefinementMethod = CornerRefineMethod.Subpix;
                        parameters.CornerRefinementWinSize = 5;

                        Point2f[][] corners;
                        int[] ids;
                        Point2f[][] rejected;
                        using (Dictionary dictionary = CvAruco.GetPredefinedDictionary(PredefinedDictionaryName.Dict4X4_50))
                        {
                            CvAruco.DetectMarkers(detect, dictionary, out corners, out ids, parameters, out rejected);
                        }

                        List<double[]> found = new List<double[]>();
                        List<PointF[]> foundQuads = new List<PointF[]>();
                        List<int> foundIds = new List<int>();
                        for (int i = 0; i < ids.Length; i++)
                        {
                            if (ids[i] < 0 || ids[i] > 3 || corners[i].Length != 4)
                                continue;

                            // Pixel centres of the small copy back to pixel centres of the photo.
                            Point2f[] src = new Point2f[4];
                            for (int k = 0; k < 4; k++)
                                src[k] = new Point2f((float)((corners[i][k].X + 0.5) / shrink - 0.5), (float)((corners[i][k].Y + 0.5) / shrink - 0.5));
                            if (shrink < 1.0)
                                src = RefineCorners(source, src, shrink);

                            Point2f[] dst =
                            {
                                new Point2f(0f, 0f),
                                new Point2f((float)MarkerInches, 0f),
                                new Point2f((float)MarkerInches, (float)MarkerInches),
                                new Point2f(0f, (float)MarkerInches)
                            };

                            using (Mat h = Cv2.GetPerspectiveTransform(src, dst))
                            {
                                double[] values = new double[9];
                                for (int r = 0; r < 3; r++)
                                {
                                    for (int c = 0; c < 3; c++)
                                        values[r * 3 + c] = h.At<double>(r, c);
                                }

                                found.Add(values);
                            }

                            PointF[] quad = new PointF[4];
                            for (int k = 0; k < 4; k++)
                                quad[k] = new PointF(src[k].X, src[k].Y);
                            foundQuads.Add(quad);
                            foundIds.Add(ids[i]);
                        }

                        if (found.Count == 0)
                            return false;

                        mappings = found.ToArray();
                        quads = foundQuads.ToArray();
                        markerIds = foundIds.ToArray();

                        double layoutFit;
                        double[] layout = LayoutMapping(quads, markerIds, out layoutFit);
                        if (layout != null)
                        {
                            mappings = new[] { layout };
                            fit = layoutFit;
                            onMat = true;
                            return true;
                        }

                        // Each marker alone stretches its own 2 in square across the whole board, so small corner
                        // errors become large ones at the far end.
                        double[] joint = JointMapping(quads, found, out fit);
                        if (joint != null)
                            mappings = new[] { joint };
                        else
                            fit = 0;
                        return true;
                    }
                    finally
                    {
                        if (small != null)
                            small.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Exception inner = ex;
                while (inner.InnerException != null)
                    inner = inner.InnerException;
                error = inner.GetType().Name + ": " + inner.Message;
                return false;
            }
        }


        // Markers IDs 0 to 3 sit at known places on the printed 30 x 20 in mat, so every corner has a known
        // spot in inches. Fitting one mapping to all of them ties the scale to the full span between markers.
        // Needs two mat markers. Returns null when the corners miss their printed spots by more than
        // 0.15 in on average (loose markers, not the mat, or a misread).
        static double[] LayoutMapping(PointF[][] quads, int[] ids, out double fit)
        {
            fit = 0;
            List<Point2d> from = new List<Point2d>();
            List<Point2d> to = new List<Point2d>();
            int count = 0;
            for (int m = 0; m < quads.Length; m++)
            {
                Point3f[] world = MatCorners(ids[m]);
                if (world == null)
                    continue;
                count++;
                for (int k = 0; k < 4; k++)
                {
                    from.Add(new Point2d(quads[m][k].X, quads[m][k].Y));
                    to.Add(new Point2d(world[k].X, world[k].Y));
                }
            }

            if (count < 2)
                return null;

            double[] h = new double[9];
            using (Mat found = Cv2.FindHomography(from, to, 0))
            {
                if (found == null || found.Empty())
                    return null;
                for (int r = 0; r < 3; r++)
                {
                    for (int c = 0; c < 3; c++)
                        h[r * 3 + c] = found.Get<double>(r, c);
                }
            }

            double sum = 0;
            for (int i = 0; i < from.Count; i++)
            {
                PointF mapped = Map(h, new PointF((float)from[i].X, (float)from[i].Y));
                double dx = mapped.X - to[i].X;
                double dy = mapped.Y - to[i].Y;
                sum += dx * dx + dy * dy;
            }

            fit = Math.Sqrt(sum / from.Count);
            return fit <= 0.15 ? h : null;
        }


        // One mapping for all markers on the plane. Their places relative to each other are unknown, so this
        // alternates: map every corner with the current guess, set a perfect 2 in square where each marker
        // landed (turned and moved, not scaled), then fit one mapping from all corners to those squares.
        // Returns null for a single marker, or when the markers do not agree (not flat, or misread).
        static double[] JointMapping(PointF[][] quads, List<double[]> single, out double fit)
        {
            fit = 0;
            if (quads.Length < 2)
                return null;

            int start = 0;
            double biggest = 0;
            for (int m = 0; m < quads.Length; m++)
            {
                double size = Distance(quads[m][0], quads[m][2]) + Distance(quads[m][1], quads[m][3]);
                if (size > biggest)
                {
                    biggest = size;
                    start = m;
                }
            }

            double[] h = (double[])single[start].Clone();
            Point2d[] from = new Point2d[quads.Length * 4];
            for (int m = 0; m < quads.Length; m++)
            {
                for (int k = 0; k < 4; k++)
                    from[m * 4 + k] = new Point2d(quads[m][k].X, quads[m][k].Y);
            }

            double half = MarkerInches / 2;
            double[] squareX = { -half, half, half, -half };
            double[] squareY = { -half, -half, half, half };
            double previous = double.MaxValue;
            for (int round = 0; round < 200; round++)
            {
                Point2d[] to = new Point2d[from.Length];
                double sum = 0;
                for (int m = 0; m < quads.Length; m++)
                {
                    PointF[] mapped = new PointF[4];
                    double cx = 0;
                    double cy = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        mapped[k] = Map(h, quads[m][k]);
                        cx += mapped[k].X / 4;
                        cy += mapped[k].Y / 4;
                    }

                    double dot = 0;
                    double cross = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        double px = mapped[k].X - cx;
                        double py = mapped[k].Y - cy;
                        dot += squareX[k] * px + squareY[k] * py;
                        cross += squareX[k] * py - squareY[k] * px;
                    }

                    double angle = Math.Atan2(cross, dot);
                    double cos = Math.Cos(angle);
                    double sin = Math.Sin(angle);
                    for (int k = 0; k < 4; k++)
                    {
                        double tx = cx + cos * squareX[k] - sin * squareY[k];
                        double ty = cy + sin * squareX[k] + cos * squareY[k];
                        to[m * 4 + k] = new Point2d(tx, ty);
                        double dx = tx - mapped[k].X;
                        double dy = ty - mapped[k].Y;
                        sum += dx * dx + dy * dy;
                    }
                }

                fit = Math.Sqrt(sum / from.Length);
                if (previous - fit < 1e-7 && round > 5)
                    break;
                previous = fit;

                using (Mat next = Cv2.FindHomography(from, to, 0))
                {
                    if (next == null || next.Empty())
                        return null;
                    for (int r = 0; r < 3; r++)
                    {
                        for (int c = 0; c < 3; c++)
                            h[r * 3 + c] = next.Get<double>(r, c);
                    }
                }
            }

            // Printed markers lie within a hundredth or two of perfect squares. Far worse means one was misread
            // or they are not on one flat plane, so fall back to each marker on its own.
            if (fit > 0.1)
                return null;
            return h;
        }


        // Camera height above the mat, in inches. The four printed markers sit at known places on the
        // 30 x 20 in sheet, so SolvePnP can recover the camera pose. Height is along the mat normal.
        // Focal length uses the C920 horizontal field of view unless the lens was calibrated (intrinsics fx, fy,
        // cx, cy for the undistorted frame); other overhead webcams are close enough for this correction.
        // Returns 0 when the pose cannot be solved.
        public static double CameraHeightInches(Bitmap source, int[] markerIds, PointF[][] quads)
        {
            return CameraHeightInches(source, markerIds, quads, null);
        }


        public static double CameraHeightInches(Bitmap source, int[] markerIds, PointF[][] quads, double[] intrinsics)
        {
            if (source == null || markerIds == null || quads == null || markerIds.Length == 0
                || markerIds.Length != quads.Length)
                return 0;

            try
            {
                List<Point3f> objectPoints = new List<Point3f>();
                List<Point2f> imagePoints = new List<Point2f>();
                for (int m = 0; m < markerIds.Length; m++)
                {
                    Point3f[] world = MatCorners(markerIds[m]);
                    if (world == null || quads[m] == null || quads[m].Length != 4)
                        continue;
                    for (int k = 0; k < 4; k++)
                    {
                        objectPoints.Add(world[k]);
                        imagePoints.Add(new Point2f(quads[m][k].X, quads[m][k].Y));
                    }
                }

                if (objectPoints.Count < 4)
                    return 0;

                double hfov = 70.42 * Math.PI / 180.0;
                double fx = (source.Width / 2.0) / Math.Tan(hfov / 2.0);
                double fy = fx;
                double cx = source.Width / 2.0;
                double cy = source.Height / 2.0;
                if (intrinsics != null && intrinsics.Length == 4)
                {
                    fx = intrinsics[0];
                    fy = intrinsics[1];
                    cx = intrinsics[2];
                    cy = intrinsics[3];
                }
                Mat camera = new Mat(3, 3, MatType.CV_64FC1);
                Mat dist = new Mat(1, 5, MatType.CV_64FC1, Scalar.All(0));
                Mat rvec = new Mat();
                Mat tvec = new Mat();
                Mat rotation = new Mat();
                try
                {
                    camera.Set<double>(0, 0, fx);
                    camera.Set<double>(0, 1, 0);
                    camera.Set<double>(0, 2, cx);
                    camera.Set<double>(1, 0, 0);
                    camera.Set<double>(1, 1, fy);
                    camera.Set<double>(1, 2, cy);
                    camera.Set<double>(2, 0, 0);
                    camera.Set<double>(2, 1, 0);
                    camera.Set<double>(2, 2, 1);

                    Cv2.SolvePnP(InputArray.Create(objectPoints.ToArray()), InputArray.Create(imagePoints.ToArray()),
                        camera, dist, rvec, tvec);
                    Cv2.Rodrigues(rvec, rotation);
                    // Camera centre in mat coordinates: C = -R^T t. Height is |C.z| if the mat is Z = 0.
                    double r02 = rotation.At<double>(0, 2);
                    double r12 = rotation.At<double>(1, 2);
                    double r22 = rotation.At<double>(2, 2);
                    double tx = tvec.At<double>(0);
                    double ty = tvec.At<double>(1);
                    double tz = tvec.At<double>(2);
                    double cz = -(r02 * tx + r12 * ty + r22 * tz);
                    double height = Math.Abs(cz);
                    if (height < 6 || height > 96)
                        return 0;
                    return height;
                }
                finally
                {
                    camera.Dispose();
                    dist.Dispose();
                    rvec.Dispose();
                    tvec.Dispose();
                    rotation.Dispose();
                }
            }
            catch (Exception)
            {
                return 0;
            }
        }


        // ArUco corner order: marker top-left, top-right, bottom-right, bottom-left, with the marker upright
        // on the mat. World origin is the mat's lower-left, X right, Y up, Z toward the camera.
        static Point3f[] MatCorners(int id)
        {
            const double matW = 30.0;
            const double matH = 20.0;
            const double inset = 0.25;
            double x0;
            double y0;
            if (id == 0)
            {
                x0 = inset;
                y0 = matH - inset - MarkerInches;
            }
            else if (id == 1)
            {
                x0 = matW - inset - MarkerInches;
                y0 = matH - inset - MarkerInches;
            }
            else if (id == 2)
            {
                x0 = matW - inset - MarkerInches;
                y0 = inset;
            }
            else if (id == 3)
            {
                x0 = inset;
                y0 = inset;
            }
            else
            {
                return null;
            }

            return new[]
            {
                new Point3f((float)x0, (float)(y0 + MarkerInches), 0f),
                new Point3f((float)(x0 + MarkerInches), (float)(y0 + MarkerInches), 0f),
                new Point3f((float)(x0 + MarkerInches), (float)y0, 0f),
                new Point3f((float)x0, (float)y0, 0f)
            };
        }


        static double Distance(PointF a, PointF b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }


        // Corners found on the small copy sit a fraction of a small pixel inside the marker, which makes every
        // board read slightly large. Look again on the photo's own pixels around each corner.
        static Point2f[] RefineCorners(Bitmap source, Point2f[] corners, double shrink)
        {
            double side = 0;
            for (int k = 0; k < 4; k++)
            {
                Point2f a = corners[k];
                Point2f b = corners[(k + 1) % 4];
                side += Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)) / 4.0;
            }

            // A marker is 6 cells across. Keep the window inside the black border cell.
            int win = (int)Math.Round(Math.Max(5.0, 5.0 / shrink));
            win = Math.Min(win, (int)(side / 12));
            if (win < 3)
                return corners;

            float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
            foreach (Point2f p in corners)
            {
                left = Math.Min(left, p.X);
                top = Math.Min(top, p.Y);
                right = Math.Max(right, p.X);
                bottom = Math.Max(bottom, p.Y);
            }

            int pad = 2 * win + 4;
            int ox = Math.Max(0, (int)Math.Floor(left) - pad);
            int oy = Math.Max(0, (int)Math.Floor(top) - pad);
            int w = Math.Min(source.Width, (int)Math.Ceiling(right) + pad) - ox;
            int h = Math.Min(source.Height, (int)Math.Ceiling(bottom) + pad) - oy;
            if (w <= 2 * win + 2 || h <= 2 * win + 2)
                return corners;

            byte[] gray = GrayRegion(source, new Rectangle(ox, oy, w, h));
            Point2f[] local = new Point2f[4];
            for (int k = 0; k < 4; k++)
                local[k] = new Point2f(corners[k].X - ox, corners[k].Y - oy);

            Point2f[] refined;
            using (Mat crop = new Mat(h, w, MatType.CV_8UC1, gray))
            {
                refined = Cv2.CornerSubPix(crop, local, new OpenCvSharp.Size(win, win), new OpenCvSharp.Size(-1, -1),
                    new TermCriteria(CriteriaTypes.Count | CriteriaTypes.Eps, 40, 0.001));
            }

            Point2f[] result = new Point2f[4];
            for (int k = 0; k < 4; k++)
            {
                Point2f p = new Point2f(refined[k].X + ox, refined[k].Y + oy);
                // A corner that wanders more than a small pixel or two found something else.
                double dx = p.X - corners[k].X;
                double dy = p.Y - corners[k].Y;
                if (dx * dx + dy * dy > 4.0 / (shrink * shrink))
                    return corners;
                result[k] = p;
            }

            return result;
        }


        // Grey image at the given size, one byte per pixel, rows without padding.
        static byte[] GrayPixels(Bitmap source, int width, int height)
        {
            using (Bitmap copy = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(copy))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                    g.DrawImage(source, 0, 0, width, height);
                }

                System.Drawing.Imaging.BitmapData data = copy.LockBits(new Rectangle(0, 0, width, height),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                try
                {
                    byte[] row = new byte[data.Stride];
                    byte[] gray = new byte[width * height];
                    for (int y = 0; y < height; y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, data.Stride);
                        for (int x = 0; x < width; x++)
                        {
                            int b = row[x * 3];
                            int gch = row[x * 3 + 1];
                            int r = row[x * 3 + 2];
                            gray[y * width + x] = (byte)((r * 299 + gch * 587 + b * 114) / 1000);
                        }
                    }

                    return gray;
                }
                finally
                {
                    copy.UnlockBits(data);
                }
            }
        }


        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryEx(string fileName, IntPtr file, uint flags);

        static bool _preloaded;
        static string _preloadError;

        // Rhino does not always look next to the plugin for native files, so load OpenCvSharpExtern.dll by full path.
        internal static string PreloadNative()
        {
            if (_preloaded)
                return _preloadError;

            string folder = System.IO.Path.GetDirectoryName(typeof(MarkerScale).Assembly.Location);
            string arch = Environment.Is64BitProcess ? "x64" : "x86";
            string[] candidates =
            {
                System.IO.Path.Combine(folder, "dll", arch, "OpenCvSharpExtern.dll"),
                System.IO.Path.Combine(folder, "runtimes", "win-" + arch, "native", "OpenCvSharpExtern.dll"),
                System.IO.Path.Combine(folder, "OpenCvSharpExtern.dll")
            };

            string path = null;
            foreach (string candidate in candidates)
            {
                if (System.IO.File.Exists(candidate))
                {
                    path = candidate;
                    break;
                }
            }

            if (path == null)
            {
                _preloadError = "OpenCvSharpExtern.dll not found under " + folder;
            }
            else
            {
                // 0x8 = LOAD_WITH_ALTERED_SEARCH_PATH, so its own dependencies are found in the same folder.
                IntPtr handle = LoadLibraryEx(path, IntPtr.Zero, 0x8);
                if (handle == IntPtr.Zero)
                    _preloadError = "Windows error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + " loading " + path;
            }

            _preloaded = true;
            return _preloadError;
        }


        // Smallest rotated rectangle around the board points, as four corners in order around the edge.
        public static PointF[] BoxAround(List<PointF> points)
        {
            if (points == null || points.Count < 3)
                return null;

            Point2f[] cloud = new Point2f[points.Count];
            for (int i = 0; i < cloud.Length; i++)
                cloud[i] = new Point2f(points[i].X, points[i].Y);

            Point2f[] hull = Cv2.ConvexHull(cloud);
            RotatedRect rect = Cv2.MinAreaRect(hull);
            Point2f[] box = rect.Points();

            PointF[] corners = new PointF[4];
            for (int i = 0; i < 4; i++)
                corners[i] = new PointF(box[i].X, box[i].Y);
            return corners;
        }


        // Moves each side of the rough box onto the bright-to-dark step at the board's edge in the full photo,
        // then fits a straight line through those points that ignores the odd stray one. Corners are where
        // neighbouring lines meet. A side without enough clean steps keeps its rough position.
        // Search is how far either side of the rough edge to look, in full-photo pixels.
        public static PointF[] FitEdges(Bitmap source, PointF[] box, double search, out int fitted)
        {
            return FitEdges(source, box, search, out fitted, false);
        }


        // On a white mat, preferStrongest picks the sharp wood-to-paper step instead of the weak fade at the
        // tip of a soft shadow, which otherwise leaves the rough box too big.
        public static PointF[] FitEdges(Bitmap source, PointF[] box, double search, out int fitted,
            bool preferStrongest)
        {
            fitted = 0;
            if (source == null || box == null || box.Length != 4)
                return box;

            PointF[] original = box;
            try
            {
                // Only the strip around the box is read. A whole phone photo is too slow to convert every time.
                double margin = 3 * search + 4;
                double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    left = Math.Min(left, box[i].X);
                    top = Math.Min(top, box[i].Y);
                    right = Math.Max(right, box[i].X);
                    bottom = Math.Max(bottom, box[i].Y);
                }

                int ox = Math.Max(0, (int)Math.Floor(left - margin));
                int oy = Math.Max(0, (int)Math.Floor(top - margin));
                int w = Math.Min(source.Width, (int)Math.Ceiling(right + margin)) - ox;
                int h = Math.Min(source.Height, (int)Math.Ceiling(bottom + margin)) - oy;
                if (w < 4 || h < 4)
                    return original;
                byte[] gray;
                byte[] yellow;
                ColourRegion(source, new Rectangle(ox, oy, w, h), out gray, out yellow);

                box = new PointF[4];
                for (int i = 0; i < 4; i++)
                    box[i] = new PointF(original[i].X - ox, original[i].Y - oy);

                double cx = 0;
                double cy = 0;
                for (int i = 0; i < 4; i++)
                {
                    cx += box[i].X / 4.0;
                    cy += box[i].Y / 4.0;
                }

                // Each side as a point and a direction.
                double[][] lines = new double[4][];
                int sidesFitted = 0;
                for (int s = 0; s < 4; s++)
                {
                    PointF a = box[s];
                    PointF b = box[(s + 1) % 4];
                    double dx = b.X - a.X;
                    double dy = b.Y - a.Y;
                    double length = Math.Sqrt(dx * dx + dy * dy);
                    lines[s] = new double[] { a.X, a.Y, dx, dy };
                    if (length < 10)
                        continue;

                    double tx = dx / length;
                    double ty = dy / length;
                    double nx = -ty;
                    double ny = tx;
                    double mx = 0.5 * (a.X + b.X) - cx;
                    double my = 0.5 * (a.Y + b.Y) - cy;
                    if (mx * nx + my * ny < 0)
                    {
                        nx = -nx;
                        ny = -ny;
                    }

                    // Stay off the ends, where the corner and the other side confuse the step.
                    int samples = Math.Max(20, Math.Min(200, (int)(length / 4)));
                    List<Point2f> hits = new List<Point2f>();
                    for (int k = 0; k < samples; k++)
                    {
                        double t = 0.1 + 0.8 * k / (samples - 1);
                        double px = a.X + t * dx;
                        double py = a.Y + t * dy;
                        double offset;
                        if (EdgeAcross(gray, yellow, w, h, px, py, nx, ny, tx, ty, search, preferStrongest,
                            out offset))
                            hits.Add(new Point2f((float)(px + nx * offset), (float)(py + ny * offset)));
                    }

                    if (hits.Count < 8)
                        continue;

                    Line2D line = Cv2.FitLine(hits, DistanceTypes.Huber, 0, 0.01, 0.01);
                    lines[s] = new double[] { line.X1, line.Y1, line.Vx, line.Vy };
                    sidesFitted++;
                }

                if (sidesFitted == 0)
                    return original;

                PointF[] corners = new PointF[4];
                for (int i = 0; i < 4; i++)
                {
                    PointF meet;
                    if (!Intersect(lines[(i + 3) % 4], lines[i], out meet))
                        return original;
                    double ex = meet.X - box[i].X;
                    double ey = meet.Y - box[i].Y;
                    // A corner that jumps well past the search band means a side locked onto something else.
                    if (ex * ex + ey * ey > 9 * search * search)
                        return original;
                    corners[i] = new PointF(meet.X + ox, meet.Y + oy);
                }

                fitted = sidesFitted;
                return corners;
            }
            catch (Exception)
            {
                fitted = 0;
                return original;
            }
        }


        // The rough box comes from a mask about 700 px wide, so each side can sit a mask pixel (about 3 photo
        // pixels at 1920) off the board. Walk across every side on the full photo and find where
        // orange (red minus blue) crosses halfway between board and paper. Orange ignores grey shadow and counts
        // bark as board. Each side moves, parallel, to the 95th percentile of its crossings: the board's widest
        // extent without one stray pixel deciding it. Sides stay parallel, so the box stays a rectangle.
        // Reach is how far either side of the current side to look, in photo pixels.
        public static PointF[] RefineEnvelope(Bitmap source, PointF[] box, double reach, out int refined)
        {
            refined = 0;
            if (source == null || box == null || box.Length != 4)
                return box;

            try
            {
                double margin = reach + 6;
                double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    left = Math.Min(left, box[i].X);
                    top = Math.Min(top, box[i].Y);
                    right = Math.Max(right, box[i].X);
                    bottom = Math.Max(bottom, box[i].Y);
                }

                int ox = Math.Max(0, (int)Math.Floor(left - margin));
                int oy = Math.Max(0, (int)Math.Floor(top - margin));
                int w = Math.Min(source.Width, (int)Math.Ceiling(right + margin)) - ox;
                int h = Math.Min(source.Height, (int)Math.Ceiling(bottom + margin)) - oy;
                if (w < 4 || h < 4)
                    return box;
                byte[] gray;
                byte[] yellow;
                ColourRegion(source, new Rectangle(ox, oy, w, h), out gray, out yellow);

                PointF[] local = new PointF[4];
                double cx = 0;
                double cy = 0;
                for (int i = 0; i < 4; i++)
                {
                    local[i] = new PointF(box[i].X - ox, box[i].Y - oy);
                    cx += local[i].X / 4.0;
                    cy += local[i].Y / 4.0;
                }

                const double Step = 0.5;
                int count = (int)(2 * reach / Step) + 1;
                double[][] lines = new double[4][];
                for (int s = 0; s < 4; s++)
                {
                    PointF a = local[s];
                    PointF b = local[(s + 1) % 4];
                    double dx = b.X - a.X;
                    double dy = b.Y - a.Y;
                    double length = Math.Sqrt(dx * dx + dy * dy);
                    lines[s] = new double[] { a.X, a.Y, dx, dy };
                    if (length < 10)
                        continue;

                    double tx = dx / length;
                    double ty = dy / length;
                    double nx = -ty;
                    double ny = tx;
                    if ((0.5 * (a.X + b.X) - cx) * nx + (0.5 * (a.Y + b.Y) - cy) * ny < 0)
                    {
                        nx = -nx;
                        ny = -ny;
                    }

                    int samples = Math.Max(30, Math.Min(400, (int)(length / 3)));
                    List<double> crossings = new List<double>();
                    double[] profile = new double[count];
                    for (int k = 0; k < samples; k++)
                    {
                        double t = 0.03 + 0.94 * k / (samples - 1);
                        double px = a.X + t * dx;
                        double py = a.Y + t * dy;
                        bool inside = true;
                        for (int i = 0; i < count && inside; i++)
                        {
                            double o = -reach + Step * i;
                            double sum = 0;
                            for (int j = -1; j <= 1; j++)
                            {
                                double v = Sample(yellow, w, h, px + nx * o + tx * j, py + ny * o + ty * j);
                                if (v < 0)
                                {
                                    inside = false;
                                    break;
                                }
                                sum += v - 128;
                            }

                            profile[i] = sum / 3.0;
                        }

                        if (!inside)
                            continue;

                        double board = Mean(profile, 0, 3);
                        double paper = Mean(profile, count - 4, count - 1);
                        if (board - paper < 20)
                            continue;
                        double level = 0.5 * (board + paper);
                        // Outermost crossing: walk in from the paper end to the first board-coloured sample.
                        for (int i = count - 2; i >= 1; i--)
                        {
                            if (profile[i] < level)
                                continue;
                            double frac = (profile[i] - level) / Math.Max(1e-9, profile[i] - profile[i + 1]);
                            crossings.Add(-reach + Step * (i + Math.Max(0, Math.Min(1, frac))));
                            break;
                        }
                    }

                    if (crossings.Count < 0.3 * samples)
                        continue;

                    crossings.Sort();
                    double shift = crossings[(int)(0.95 * (crossings.Count - 1))];
                    lines[s] = new double[] { a.X + nx * shift, a.Y + ny * shift, dx, dy };
                    refined++;
                }

                if (refined == 0)
                    return box;

                PointF[] corners = new PointF[4];
                for (int i = 0; i < 4; i++)
                {
                    PointF meet;
                    if (!Intersect(lines[(i + 3) % 4], lines[i], out meet))
                    {
                        refined = 0;
                        return box;
                    }

                    corners[i] = new PointF(meet.X + ox, meet.Y + oy);
                }

                return corners;
            }
            catch (Exception)
            {
                refined = 0;
                return box;
            }
        }


        // Grey copy of one rectangle of the photo at its own pixels, one byte per pixel, rows without padding.
        static byte[] GrayRegion(Bitmap source, Rectangle rect)
        {
            using (Bitmap crop = source.Clone(rect, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            {
                System.Drawing.Imaging.BitmapData data = crop.LockBits(new Rectangle(0, 0, rect.Width, rect.Height),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                try
                {
                    int stride = Math.Abs(data.Stride);
                    byte[] raw = new byte[stride * rect.Height];
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                    byte[] gray = new byte[rect.Width * rect.Height];
                    for (int y = 0; y < rect.Height; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < rect.Width; x++)
                        {
                            int b = raw[row + x * 3];
                            int gch = raw[row + x * 3 + 1];
                            int r = raw[row + x * 3 + 2];
                            gray[y * rect.Width + x] = (byte)((r * 299 + gch * 587 + b * 114) / 1000);
                        }
                    }

                    return gray;
                }
                finally
                {
                    crop.UnlockBits(data);
                }
            }
        }


        // Grey copy and orange (red minus blue, plus 128) of one rectangle of the photo at its own pixels.
        static void ColourRegion(Bitmap source, Rectangle rect, out byte[] gray, out byte[] yellow)
        {
            using (Bitmap crop = source.Clone(rect, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
            {
                System.Drawing.Imaging.BitmapData data = crop.LockBits(new Rectangle(0, 0, rect.Width, rect.Height),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                try
                {
                    int stride = Math.Abs(data.Stride);
                    byte[] raw = new byte[stride * rect.Height];
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                    gray = new byte[rect.Width * rect.Height];
                    yellow = new byte[rect.Width * rect.Height];
                    for (int y = 0; y < rect.Height; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < rect.Width; x++)
                        {
                            int b = raw[row + x * 3];
                            int gch = raw[row + x * 3 + 1];
                            int r = raw[row + x * 3 + 2];
                            gray[y * rect.Width + x] = (byte)((r * 299 + gch * 587 + b * 114) / 1000);
                            yellow[y * rect.Width + x] = (byte)Math.Max(0, Math.Min(255, r - b + 128));
                        }
                    }
                }
                finally
                {
                    crop.UnlockBits(data);
                }
            }
        }


        // Profile across the edge of brightness plus orange, averaged over a short strip along it. Pine on a
        // dark floor is bright and orange, so its edge is a steep drop going outward. On a white mat the board
        // is darker than the paper, so the same walk finds a rise in brightness and a drop in orange; that
        // inverted step is handled below. The outermost strong step with wood colour just inside it wins.
        static bool EdgeAcross(byte[] gray, byte[] yellow, int w, int h, double px, double py, double nx, double ny,
            double tx, double ty, double search, bool preferStrongest, out double offset)
        {
            offset = 0;
            int reach = Math.Max(3, (int)Math.Ceiling(search));
            int inside = 2 * reach;
            int count = 2 * inside + 1;
            double[] bright = new double[count];
            double[] orange = new double[count];
            double[] profile = new double[count];
            for (int i = 0; i < count; i++)
            {
                double o = i - inside;
                double sumBright = 0;
                double sumOrange = 0;
                for (int j = -2; j <= 2; j++)
                {
                    double x = px + nx * o + tx * j;
                    double y = py + ny * o + ty * j;
                    double value = Sample(gray, w, h, x, y);
                    if (value < 0)
                        return false;
                    sumBright += value;
                    sumOrange += Sample(yellow, w, h, x, y) - 128;
                }

                bright[i] = sumBright / 5.0;
                orange[i] = sumOrange / 5.0;
                profile[i] = bright[i] + orange[i];
            }

            double[] slope = new double[count];
            for (int i = 1; i < count - 1; i++)
                slope[i] = 0.5 * (profile[i + 1] - profile[i - 1]);

            // Wood to background, from the ends of the profile. Positive: wood brighter (dark floor).
            // Negative: wood darker (white mat).
            double contrast = Mean(profile, 0, 4) - Mean(profile, count - 5, count - 1);
            bool woodBrighter = contrast >= 20;
            bool woodDarker = contrast <= -20;
            if (!woodBrighter && !woodDarker)
            {
                // Brightness alone can cancel orange on a pale mat. Use orange drop as the edge signal.
                contrast = Mean(orange, 0, 4) - Mean(orange, count - 5, count - 1);
                if (contrast < 20)
                    return false;
                for (int i = 0; i < count; i++)
                    profile[i] = orange[i];
                for (int i = 1; i < count - 1; i++)
                    slope[i] = 0.5 * (profile[i + 1] - profile[i - 1]);
                woodBrighter = true;
            }

            double absContrast = Math.Abs(contrast);
            double steepest = 0;
            for (int i = 1; i < count - 1; i++)
            {
                double strength = woodBrighter ? -slope[i] : slope[i];
                if (strength > steepest)
                    steepest = strength;
            }

            // Grey levels per pixel. Below this it is grain or noise, not the board's edge.
            if (steepest < 4)
                return false;

            int best = -1;
            int innermost = -1;
            double bestStrength = -1;
            for (int i = count - 3; i >= 2; i--)
            {
                double strength = woodBrighter ? -slope[i] : slope[i];
                bool peak = woodBrighter
                    ? slope[i] <= slope[i - 1] && slope[i] <= slope[i + 1]
                    : slope[i] >= slope[i - 1] && slope[i] >= slope[i + 1];
                if (strength < 0.5 * steepest || !peak)
                    continue;
                // A real edge keeps the outside on the other side of the step.
                double step = woodBrighter
                    ? Mean(profile, i - 8, i - 3) - Mean(profile, i + 3, i + 8)
                    : Mean(profile, i + 3, i + 8) - Mean(profile, i - 8, i - 3);
                if (step < 0.25 * absContrast)
                    continue;
                innermost = i;
                bool woodInside = Mean(orange, i - 8, i - 3) >= 0.25 * Mean(bright, i - 8, i - 3)
                    || Mean(orange, i - 8, i - 3) >= 20;
                if (!woodInside)
                    continue;
                // Default: outermost (rounded arris on a dark floor). Mat: strongest (skip shadow fade).
                if (preferStrongest)
                {
                    if (strength > bestStrength)
                    {
                        bestStrength = strength;
                        best = i;
                    }
                }
                else if (best < 0)
                {
                    best = i;
                }
            }

            // Very pale wood can fail the colour test. Then take the first step out from the board.
            if (best < 0)
                best = innermost;
            if (best < 0)
                return false;

            double y0 = slope[best - 1];
            double y1 = slope[best];
            double y2 = slope[best + 1];
            double denom = y0 - 2 * y1 + y2;
            double shift = Math.Abs(denom) > 1e-9 ? 0.5 * (y0 - y2) / denom : 0;
            shift = Math.Max(-0.5, Math.Min(0.5, shift));
            offset = best - inside + shift;
            return true;
        }


        // Average of profile[from..to], clipped to the ends.
        static double Mean(double[] values, int from, int to)
        {
            from = Math.Max(0, from);
            to = Math.Min(values.Length - 1, to);
            double sum = 0;
            for (int i = from; i <= to; i++)
                sum += values[i];
            return to >= from ? sum / (to - from + 1) : 0;
        }


        static double Sample(byte[] gray, int w, int h, double x, double y)
        {
            if (x < 0 || y < 0 || x >= w - 1 || y >= h - 1)
                return -1;
            int x0 = (int)x;
            int y0 = (int)y;
            double fx = x - x0;
            double fy = y - y0;
            int i = y0 * w + x0;
            return gray[i] * (1 - fx) * (1 - fy) + gray[i + 1] * fx * (1 - fy)
                + gray[i + w] * (1 - fx) * fy + gray[i + w + 1] * fx * fy;
        }


        static bool Intersect(double[] l1, double[] l2, out PointF meet)
        {
            meet = PointF.Empty;
            double cross = l1[2] * l2[3] - l1[3] * l2[2];
            double n1 = Math.Sqrt(l1[2] * l1[2] + l1[3] * l1[3]);
            double n2 = Math.Sqrt(l2[2] * l2[2] + l2[3] * l2[3]);
            if (n1 < 1e-9 || n2 < 1e-9 || Math.Abs(cross) < 1e-3 * n1 * n2)
                return false;
            double s = ((l2[0] - l1[0]) * l2[3] - (l2[1] - l1[1]) * l2[2]) / cross;
            meet = new PointF((float)(l1[0] + s * l1[2]), (float)(l1[1] + s * l1[3]));
            return true;
        }


        public static PointF Map(double[] h, PointF p)
        {
            double x = h[0] * p.X + h[1] * p.Y + h[2];
            double y = h[3] * p.X + h[4] * p.Y + h[5];
            double w = h[6] * p.X + h[7] * p.Y + h[8];
            if (Math.Abs(w) < 1e-12)
                w = 1e-12;
            return new PointF((float)(x / w), (float)(y / w));
        }
    }
}
