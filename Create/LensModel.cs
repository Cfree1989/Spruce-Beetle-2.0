using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using OpenCvSharp;


namespace SpruceBeetle.Create
{
    // One camera's lens bend, measured once from photos of a printed checkerboard (OpenCV's standard
    // calibration), and the map that straightens each frame. Webcam lenses such as the C920's are wide and
    // bend straight lines most toward the frame edges, where long boards and the mat markers sit. Measure
    // straightens every camera frame before it looks for markers or the board, so the mat mapping and the
    // board's outline are both taken in a straight-line image.
    sealed class LensModel : IDisposable
    {
        public int Width;
        public int Height;
        public double Fx, Fy, Cx, Cy;
        public double[] Distortion = new double[5];
        public double Rms;
        public int Views;
        // Camera matrix of the straightened frame. The whole original frame is kept (alpha 1), so the edges
        // get a thin black border and the focal length shrinks slightly.
        public double[] Straightened;

        Mat _mapX;
        Mat _mapY;
        readonly object _sync = new object();

        static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpruceBeetle"); }
        }


        static string FileFor(string moniker, int width, int height)
        {
            int hash = 17;
            foreach (char c in moniker ?? "")
                hash = unchecked(hash * 31 + c);
            return Path.Combine(Folder, "lens-" + ((uint)hash).ToString("x8") + "-" + width + "x" + height + ".txt");
        }


        public static LensModel Load(string moniker, int width, int height)
        {
            try
            {
                string path = FileFor(moniker, width, height);
                if (!File.Exists(path))
                    return null;

                Dictionary<string, double> values = new Dictionary<string, double>();
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] parts = line.Split('=');
                    double v;
                    if (parts.Length == 2 && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                        values[parts[0].Trim()] = v;
                }

                LensModel model = new LensModel();
                model.Width = (int)values["width"];
                model.Height = (int)values["height"];
                model.Fx = values["fx"];
                model.Fy = values["fy"];
                model.Cx = values["cx"];
                model.Cy = values["cy"];
                for (int i = 0; i < 5; i++)
                    model.Distortion[i] = values["d" + i];
                model.Rms = values["rms"];
                model.Views = (int)values["views"];
                if (model.Width != width || model.Height != height)
                    return null;
                if (MarkerScale.PreloadNative() != null || model.Implausible() != null)
                    return null;
                return model.Prepare() ? model : null;
            }
            catch (Exception)
            {
                return null;
            }
        }


        public void Save(string moniker)
        {
            Directory.CreateDirectory(Folder);
            List<string> lines = new List<string>
            {
                "width=" + Width,
                "height=" + Height,
                "fx=" + Fx.ToString("R", CultureInfo.InvariantCulture),
                "fy=" + Fy.ToString("R", CultureInfo.InvariantCulture),
                "cx=" + Cx.ToString("R", CultureInfo.InvariantCulture),
                "cy=" + Cy.ToString("R", CultureInfo.InvariantCulture),
                "rms=" + Rms.ToString("R", CultureInfo.InvariantCulture),
                "views=" + Views
            };
            for (int i = 0; i < 5; i++)
                lines.Add("d" + i + "=" + Distortion[i].ToString("R", CultureInfo.InvariantCulture));
            File.WriteAllLines(FileFor(moniker, Width, Height), lines.ToArray());
        }


        public static void Forget(string moniker, int width, int height)
        {
            try
            {
                File.Delete(FileFor(moniker, width, height));
            }
            catch (Exception)
            {
            }
        }


        // A model the C920 could not have: refused rather than saved, because every frame is straightened with
        // it. Fit worse than 1 px; focal length outside 0.75 to 1.35 of the 70.42 degree field of view; fx and
        // fy more than 5 % apart; or straightening that moves a frame corner more than 6 % of the width.
        public string Implausible()
        {
            if (Rms > 1.0)
                return "Fit " + Rms.ToString("0.00") + " px is worse than 1 px. Hold the board still and flat.";

            double nominal = (Width / 2.0) / Math.Tan(70.42 * Math.PI / 360.0);
            if (Fx < 0.75 * nominal || Fx > 1.35 * nominal || Fy < 0.75 * nominal || Fy > 1.35 * nominal)
                return "Focal length " + Fx.ToString("0") + " px is not plausible for this camera (about "
                    + nominal.ToString("0") + "). Add more tilted views.";
            if (Math.Abs(Fx - Fy) / Fx > 0.05)
                return "Horizontal and vertical focal lengths disagree. Add more varied views.";

            using (Mat camera = CameraMatrix(Fx, Fy, Cx, Cy))
            using (Mat dist = new Mat(1, 5, MatType.CV_64FC1))
            {
                for (int i = 0; i < 5; i++)
                    dist.Set<double>(0, i, Distortion[i]);
                Point2f[] corners =
                {
                    new Point2f(0, 0), new Point2f(Width - 1, 0), new Point2f(0, Height - 1), new Point2f(Width - 1, Height - 1)
                };
                using (Mat src = Mat.FromArray(corners))
                using (Mat dst = new Mat())
                {
                    Cv2.UndistortPoints(src, dst, camera, dist, null, camera);
                    for (int i = 0; i < corners.Length; i++)
                    {
                        Point2f p = dst.At<Point2f>(i);
                        double moved = Math.Sqrt((p.X - corners[i].X) * (p.X - corners[i].X) + (p.Y - corners[i].Y) * (p.Y - corners[i].Y));
                        if (double.IsNaN(moved) || moved > 0.06 * Width)
                            return "The lens bend it found is far larger than this camera's. Recalibrate with more tilted, sharp views.";
                    }
                }
            }

            return null;
        }


        bool Prepare()
        {
            if (MarkerScale.PreloadNative() != null)
                return false;

            using (Mat camera = CameraMatrix(Fx, Fy, Cx, Cy))
            using (Mat dist = new Mat(1, 5, MatType.CV_64FC1))
            {
                for (int i = 0; i < 5; i++)
                    dist.Set<double>(0, i, Distortion[i]);
                Rect valid;
                using (Mat fresh = Cv2.GetOptimalNewCameraMatrix(camera, dist, new OpenCvSharp.Size(Width, Height), 1,
                    new OpenCvSharp.Size(Width, Height), out valid))
                {
                    Straightened = new[]
                    {
                        fresh.At<double>(0, 0), fresh.At<double>(1, 1), fresh.At<double>(0, 2), fresh.At<double>(1, 2)
                    };
                    _mapX = new Mat();
                    _mapY = new Mat();
                    Cv2.InitUndistortRectifyMap(camera, dist, new Mat(), fresh, new OpenCvSharp.Size(Width, Height),
                        MatType.CV_32FC1, _mapX, _mapY);
                }
            }

            return true;
        }


        static Mat CameraMatrix(double fx, double fy, double cx, double cy)
        {
            Mat camera = new Mat(3, 3, MatType.CV_64FC1, Scalar.All(0));
            camera.Set<double>(0, 0, fx);
            camera.Set<double>(1, 1, fy);
            camera.Set<double>(0, 2, cx);
            camera.Set<double>(1, 2, cy);
            camera.Set<double>(2, 2, 1);
            return camera;
        }


        // A straightened copy of the frame, or null when the frame is not the calibrated size.
        public Bitmap Straighten(Bitmap frame)
        {
            if (frame == null || frame.Width != Width || frame.Height != Height)
                return null;

            lock (_sync)
            {
                if (_mapX == null)
                    return null;
                using (Mat src = ToMat(frame))
                using (Mat dst = new Mat())
                {
                    Cv2.Remap(src, dst, _mapX, _mapY, InterpolationFlags.Linear, BorderTypes.Constant, Scalar.All(0));
                    return ToBitmap(dst);
                }
            }
        }


        public void Dispose()
        {
            lock (_sync)
            {
                if (_mapX != null)
                    _mapX.Dispose();
                if (_mapY != null)
                    _mapY.Dispose();
                _mapX = null;
                _mapY = null;
            }
        }


        internal static Mat ToMat(Bitmap frame)
        {
            Rectangle rect = new Rectangle(0, 0, frame.Width, frame.Height);
            BitmapData data = frame.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                Mat mat = new Mat(frame.Height, frame.Width, MatType.CV_8UC3);
                int rowBytes = frame.Width * 3;
                byte[] row = new byte[rowBytes];
                for (int y = 0; y < frame.Height; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, rowBytes);
                    Marshal.Copy(row, 0, mat.Data + (int)(y * mat.Step()), rowBytes);
                }

                return mat;
            }
            finally
            {
                frame.UnlockBits(data);
            }
        }


        static Bitmap ToBitmap(Mat mat)
        {
            Bitmap bitmap = new Bitmap(mat.Width, mat.Height, PixelFormat.Format24bppRgb);
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, mat.Width, mat.Height), ImageLockMode.WriteOnly,
                PixelFormat.Format24bppRgb);
            try
            {
                int rowBytes = mat.Width * 3;
                byte[] row = new byte[rowBytes];
                for (int y = 0; y < mat.Height; y++)
                {
                    Marshal.Copy(mat.Data + (int)(y * mat.Step()), row, 0, rowBytes);
                    Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, rowBytes);
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            return bitmap;
        }


        // Collects checkerboard views for a calibration. The printed board (Shop/LensCheckerboard) has 10 x 7
        // squares, so 9 x 6 inner corners. A view is kept only when the board sits somewhere new or at a new
        // tilt, so the set covers the whole frame, corners included, where the lens bends most.
        public sealed class Calibrator
        {
            public const int Cols = 9;
            public const int Rows = 6;
            public const int Needed = 20;
            readonly List<Point2f[]> _views = new List<Point2f[]>();
            public int Width;
            public int Height;

            public int Count => _views.Count;

            // Views tilted enough that one side of the board looks clearly longer than the opposite side.
            // Flat-on views alone cannot fix the focal length: a test with them gave fx 19,000 instead of 1360,
            // and a live run gave 3284 with huge distortion terms.
            public const int TiltedNeeded = 5;
            public int Tilted
            {
                get
                {
                    int n = 0;
                    foreach (Point2f[] view in _views)
                    {
                        double[] t = Tilt(view);
                        if (Math.Max(Math.Abs(t[0]), Math.Abs(t[1])) > 0.12)
                            n++;
                    }

                    return n;
                }
            }


            // Returns a short note on what happened with this frame.
            public string TryAdd(Bitmap frame)
            {
                string error = MarkerScale.PreloadNative();
                if (error != null)
                    return error;

                Width = frame.Width;
                Height = frame.Height;
                using (Mat colour = ToMat(frame))
                using (Mat gray = new Mat())
                {
                    Cv2.CvtColor(colour, gray, ColorConversionCodes.BGR2GRAY);
                    double shrink = Math.Min(1.0, 960.0 / gray.Width);
                    Point2f[] corners;
                    bool found;
                    using (Mat small = new Mat())
                    {
                        Cv2.Resize(gray, small, new OpenCvSharp.Size(0, 0), shrink, shrink, InterpolationFlags.Area);
                        found = Cv2.FindChessboardCorners(small, new OpenCvSharp.Size(Cols, Rows), out corners,
                            ChessboardFlags.AdaptiveThresh | ChessboardFlags.NormalizeImage | ChessboardFlags.FastCheck);
                    }

                    if (!found || corners.Length != Cols * Rows)
                        return "Checkerboard not seen. Hold it flat and fully in frame.";

                    for (int i = 0; i < corners.Length; i++)
                        corners[i] = new Point2f((float)(corners[i].X / shrink), (float)(corners[i].Y / shrink));
                    Cv2.CornerSubPix(gray, corners, new OpenCvSharp.Size(11, 11), new OpenCvSharp.Size(-1, -1),
                        new TermCriteria(CriteriaTypes.Eps | CriteriaTypes.MaxIter, 30, 0.01));

                    if (!New(corners))
                        return "Seen, but too like a view already kept. Move it somewhere new or tilt it.";
                    _views.Add(corners);
                    return "Kept view " + _views.Count + " of " + Needed + ".";
                }
            }


            // New when it moved, changed size, or tilted differently. Tilt shows as one side of the board
            // looking longer than the opposite side, and planar calibration needs tilted views to find focal length.
            bool New(Point2f[] corners)
            {
                PointF centre = Centre(corners);
                double size = Span(corners);
                double[] tilt = Tilt(corners);
                foreach (Point2f[] view in _views)
                {
                    PointF c = Centre(view);
                    double moved = Math.Sqrt((c.X - centre.X) * (c.X - centre.X) + (c.Y - centre.Y) * (c.Y - centre.Y));
                    double sizeChange = Math.Abs(Span(view) - size) / size;
                    double[] t = Tilt(view);
                    double tiltChange = Math.Max(Math.Abs(t[0] - tilt[0]), Math.Abs(t[1] - tilt[1]));
                    if (moved < 0.08 * Width && sizeChange < 0.1 && tiltChange < 0.06)
                        return false;
                }

                return true;
            }


            static double[] Tilt(Point2f[] corners)
            {
                Point2f tl = corners[0];
                Point2f tr = corners[Cols - 1];
                Point2f bl = corners[(Rows - 1) * Cols];
                Point2f br = corners[Rows * Cols - 1];
                double top = Distance(tl, tr);
                double bottom = Distance(bl, br);
                double left = Distance(tl, bl);
                double right = Distance(tr, br);
                return new[] { Math.Log(top / Math.Max(1e-6, bottom)), Math.Log(left / Math.Max(1e-6, right)) };
            }


            static double Distance(Point2f a, Point2f b)
            {
                return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
            }


            static PointF Centre(Point2f[] corners)
            {
                double x = 0, y = 0;
                foreach (Point2f p in corners)
                {
                    x += p.X;
                    y += p.Y;
                }

                return new PointF((float)(x / corners.Length), (float)(y / corners.Length));
            }


            static double Span(Point2f[] corners)
            {
                Point2f a = corners[0];
                Point2f b = corners[corners.Length - 1];
                return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
            }


            // problem says why a solved model was refused (or why there was nothing to solve).
            public LensModel Solve(out string problem)
            {
                problem = null;
                if (_views.Count < 8)
                {
                    problem = "Needs at least 8 views.";
                    return null;
                }

                if (Tilted < TiltedNeeded)
                {
                    problem = "Needs at least " + TiltedNeeded + " clearly tilted views (has " + Tilted + "). Tilt the board about 30 degrees.";
                    return null;
                }

                LensModel model = SolveRaw();
                if (model == null)
                {
                    problem = "The solve did not converge.";
                    return null;
                }

                problem = model.Implausible();
                if (problem != null)
                {
                    model.Dispose();
                    return null;
                }

                return model;
            }


            LensModel SolveRaw()
            {

                List<Mat> objectPoints = new List<Mat>();
                List<Mat> imagePoints = new List<Mat>();
                try
                {
                    Point3f[] board = new Point3f[Cols * Rows];
                    for (int r = 0; r < Rows; r++)
                    {
                        for (int c = 0; c < Cols; c++)
                            board[r * Cols + c] = new Point3f(c, r, 0);
                    }

                    foreach (Point2f[] view in _views)
                    {
                        objectPoints.Add(Mat.FromArray(board));
                        imagePoints.Add(Mat.FromArray(view));
                    }

                    using (Mat camera = CameraMatrix(Width, Width, Width / 2.0, Height / 2.0))
                    using (Mat dist = new Mat(1, 5, MatType.CV_64FC1, Scalar.All(0)))
                    {
                        Mat[] rvecs;
                        Mat[] tvecs;
                        double rms = Cv2.CalibrateCamera(objectPoints, imagePoints, new OpenCvSharp.Size(Width, Height),
                            camera, dist, out rvecs, out tvecs);
                        foreach (Mat m in rvecs)
                            m.Dispose();
                        foreach (Mat m in tvecs)
                            m.Dispose();

                        LensModel model = new LensModel();
                        model.Width = Width;
                        model.Height = Height;
                        model.Fx = camera.At<double>(0, 0);
                        model.Fy = camera.At<double>(1, 1);
                        model.Cx = camera.At<double>(0, 2);
                        model.Cy = camera.At<double>(1, 2);
                        for (int i = 0; i < 5; i++)
                            model.Distortion[i] = dist.At<double>(0, i);
                        model.Rms = rms;
                        model.Views = _views.Count;
                        return model.Prepare() ? model : null;
                    }
                }
                finally
                {
                    foreach (Mat m in objectPoints)
                        m.Dispose();
                    foreach (Mat m in imagePoints)
                        m.Dispose();
                }
            }
        }
    }
}
