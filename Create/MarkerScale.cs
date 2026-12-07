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
