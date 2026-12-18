using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;


namespace SpruceBeetle.Create
{
    // Tape checks: a board's true size typed in next to what Measure read, with the conditions of the reading.
    // One CSV row per check, so accuracy can be followed over many boards and the error split by position on
    // the mat, edge type, thickness and camera settings.
    static class MeasureCheckLog
    {
        public static string Path
        {
            get
            {
                return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "SpruceBeetle", "measure-checks.csv");
            }
        }

        const string Header = "time,measured_width,measured_length,true_width,true_length,error_width,error_length,"
            + "thickness,exposure,gain,brightness,camera_height,markers,fitted_edges,sharpened_sides,lens_corrected,"
            + "centre_x,centre_y,angle_deg,readings,spread";


        public sealed class Check
        {
            public double MeasuredWidth, MeasuredLength, TrueWidth, TrueLength;
            public double Thickness, CameraHeight, CentreX, CentreY, AngleDegrees, Spread;
            public int Exposure, Gain, Brightness, Markers, FittedEdges, SharpenedSides, Readings;
            public bool LensCorrected;
        }


        public static void Append(Check c)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            bool fresh = !File.Exists(Path);
            CultureInfo inv = CultureInfo.InvariantCulture;
            string row = string.Join(",", new[]
            {
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", inv),
                c.MeasuredWidth.ToString("0.0000", inv), c.MeasuredLength.ToString("0.0000", inv),
                c.TrueWidth.ToString("0.0000", inv), c.TrueLength.ToString("0.0000", inv),
                (c.MeasuredWidth - c.TrueWidth).ToString("0.0000", inv), (c.MeasuredLength - c.TrueLength).ToString("0.0000", inv),
                c.Thickness.ToString("0.000", inv), c.Exposure.ToString(inv), c.Gain.ToString(inv), c.Brightness.ToString(inv),
                c.CameraHeight.ToString("0.00", inv), c.Markers.ToString(inv), c.FittedEdges.ToString(inv),
                c.SharpenedSides.ToString(inv), c.LensCorrected ? "1" : "0",
                c.CentreX.ToString("0.00", inv), c.CentreY.ToString("0.00", inv), c.AngleDegrees.ToString("0.0", inv),
                c.Readings.ToString(inv), c.Spread.ToString("0.0000", inv)
            });
            using (StreamWriter writer = new StreamWriter(Path, true))
            {
                if (fresh)
                    writer.WriteLine(Header);
                writer.WriteLine(row);
            }
        }


        // Mean error (bias) and root-mean-square error for width and length over every logged check.
        public static string Summary()
        {
            if (!File.Exists(Path))
                return "No tape checks yet.";

            List<double> width = new List<double>();
            List<double> length = new List<double>();
            List<double> widthPercent = new List<double>();
            List<double> lengthPercent = new List<double>();
            foreach (string line in File.ReadAllLines(Path))
            {
                string[] parts = line.Split(',');
                double tw, tl, ew, el;
                if (parts.Length < 7
                    || !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out tw)
                    || !double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out tl)
                    || !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out ew)
                    || !double.TryParse(parts[6], NumberStyles.Float, CultureInfo.InvariantCulture, out el))
                    continue;
                width.Add(ew);
                length.Add(el);
                widthPercent.Add(100 * ew / tw);
                lengthPercent.Add(100 * el / tl);
            }

            if (width.Count == 0)
                return "No tape checks yet.";

            return width.Count + (width.Count == 1 ? " tape check" : " tape checks") + ". Width off by "
                + Signed(Mean(width)) + " in on average (" + Signed(Mean(widthPercent)) + " %), RMS " + Rms(width).ToString("0.000") + " in. "
                + "Length off by " + Signed(Mean(length)) + " in (" + Signed(Mean(lengthPercent)) + " %), RMS " + Rms(length).ToString("0.000") + " in.";
        }


        static string Signed(double value)
        {
            return (value >= 0 ? "+" : "") + value.ToString("0.000");
        }


        static double Mean(List<double> values)
        {
            double sum = 0;
            foreach (double v in values)
                sum += v;
            return sum / values.Count;
        }


        static double Rms(List<double> values)
        {
            double sum = 0;
            foreach (double v in values)
                sum += v * v;
            return Math.Sqrt(sum / values.Count);
        }


        // Inches as typed on a tape: "5 3/8", "5-3/8", "3/8", "5.375", with or without " or in.
        public static bool TryParseInches(string text, out double inches)
        {
            inches = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string t = text.Trim().TrimEnd('"').Trim();
            if (t.EndsWith("in", StringComparison.OrdinalIgnoreCase))
                t = t.Substring(0, t.Length - 2).Trim();

            Match m = Regex.Match(t, @"^(?:(\d+(?:\.\d+)?)\s*[- ]\s*)?(\d+)\s*/\s*(\d+)$");
            if (m.Success)
            {
                double whole = m.Groups[1].Success ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
                double num = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                double den = double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                if (den <= 0)
                    return false;
                inches = whole + num / den;
                return inches > 0;
            }

            return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out inches) && inches > 0;
        }
    }
}
