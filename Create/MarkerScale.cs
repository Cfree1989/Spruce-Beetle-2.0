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


        // One 3x3 mapping per marker found. Rows are stored row by row. Image pixels in, inches out.
        public static bool Find(Bitmap source, out double[][] mappings, out string error)
        {
            mappings = null;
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
                        for (int i = 0; i < ids.Length; i++)
                        {
                            if (ids[i] < 0 || ids[i] > 3 || corners[i].Length != 4)
                                continue;

                            Point2f[] src = new Point2f[4];
                            for (int k = 0; k < 4; k++)
                                src[k] = new Point2f((float)(corners[i][k].X / shrink), (float)(corners[i][k].Y / shrink));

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
                        }

                        if (found.Count == 0)
                            return false;

                        mappings = found.ToArray();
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
        static string PreloadNative()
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
            fitted = 0;
            if (source == null || box == null || box.Length != 4)
                return box;

            try
            {
                int w = source.Width;
                int h = source.Height;
                byte[] gray = GrayPixels(source, w, h);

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
                        if (EdgeAcross(gray, w, h, px, py, nx, ny, tx, ty, search, out offset))
                            hits.Add(new Point2f((float)(px + nx * offset), (float)(py + ny * offset)));
                    }

                    if (hits.Count < 8)
                        continue;

                    Line2D line = Cv2.FitLine(hits, DistanceTypes.Huber, 0, 0.01, 0.01);
                    lines[s] = new double[] { line.X1, line.Y1, line.Vx, line.Vy };
                    sidesFitted++;
                }

                if (sidesFitted == 0)
                    return box;

                PointF[] corners = new PointF[4];
                for (int i = 0; i < 4; i++)
                {
                    PointF meet;
                    if (!Intersect(lines[(i + 3) % 4], lines[i], out meet))
                        return box;
                    double ex = meet.X - box[i].X;
                    double ey = meet.Y - box[i].Y;
                    // A corner that jumps well past the search band means a side locked onto something else.
                    if (ex * ex + ey * ey > 9 * search * search)
                        return box;
                    corners[i] = meet;
                }

                fitted = sidesFitted;
                return corners;
            }
            catch (Exception)
            {
                return box;
            }
        }


        // Brightness profile across the edge, averaged over a short strip along it. The board is the bright
        // side, so the edge is a steep drop going outward. The innermost strong drop wins, which keeps the top
        // face's edge rather than a lit side face or a shadow beyond it. The rough box can include the side
        // face, so the profile starts twice as far inside as it ends outside.
        static bool EdgeAcross(byte[] gray, int w, int h, double px, double py, double nx, double ny,
            double tx, double ty, double search, out double offset)
        {
            offset = 0;
            int reach = Math.Max(3, (int)Math.Ceiling(search));
            int inside = 2 * reach;
            int count = inside + reach + 1;
            double[] profile = new double[count];
            for (int i = 0; i < count; i++)
            {
                double o = i - inside;
                double sum = 0;
                for (int j = -2; j <= 2; j++)
                {
                    double value = Sample(gray, w, h, px + nx * o + tx * j, py + ny * o + ty * j);
                    if (value < 0)
                        return false;
                    sum += value;
                }

                profile[i] = sum / 5.0;
            }

            double[] slope = new double[count];
            double steepest = 0;
            for (int i = 1; i < count - 1; i++)
            {
                slope[i] = 0.5 * (profile[i + 1] - profile[i - 1]);
                if (-slope[i] > steepest)
                    steepest = -slope[i];
            }

            // Grey levels per pixel. Below this it is grain or noise, not the board's edge.
            if (steepest < 4)
                return false;

            // Wood to floor, from the ends of the profile.
            double contrast = Mean(profile, 0, 4) - Mean(profile, count - 5, count - 1);
            if (contrast < 20)
                return false;

            int best = -1;
            for (int i = 2; i < count - 2; i++)
            {
                if (-slope[i] < 0.5 * steepest || slope[i] > slope[i - 1] || slope[i] > slope[i + 1])
                    continue;
                // A real edge stays darker past the drop. A grain line or pitch streak comes back up.
                double step = Mean(profile, i - 8, i - 3) - Mean(profile, i + 3, i + 8);
                if (step < 0.25 * contrast)
                    continue;
                best = i;
                break;
            }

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
