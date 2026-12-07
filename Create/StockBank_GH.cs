using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using GH_IO.Serialization;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;


namespace SpruceBeetle.Create
{
    public class StockBank_GH : GH_Component
    {
        class Record
        {
            public double Index;
            public double X;
            public double Y;
            public double Z;
            public bool Used;
        }

        readonly List<Record> _records = new List<Record>();
        readonly List<List<double>> _history = new List<List<double>>();
        string _file;
        bool _loadedFile;
        string _buttonNote;
        double _thickness;
        double _width;
        double _length;
        double _number;
        bool _manualReady;
        bool _numberWired;


        public StockBank_GH()
          : base(SpruceBeetle.Ribbon.Name(1, "Stock Bank"), "Bank",
              "The list of all your boards. Boards stay in this list after you disconnect the file you loaded them from. Enter stores one board from Thickness, Width, and Length.",
              "Spruce Beetle", SpruceBeetle.Ribbon.Stock)
        {
        }


        public override void CreateAttributes()
        {
            m_attributes = new StockBankAttributes(this);
        }


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Add", "A", "Connect a board you just measured. It is saved with the number written on it.", GH_ParamAccess.item);
            pManager.AddGenericParameter("Seed", "S", "Connect boards from a CSV file. A board already in the list is left as it is.", GH_ParamAccess.list);
            pManager.AddTextParameter("File", "F", "A CSV file of this list. The list is saved here when it changes, and the file is opened when the list is empty.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Thickness", "T", "Thickness of one board you are typing in. Press Enter on the component to store it.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Width", "W", "One face edge of that board, in the same units as the document.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Length", "L", "The other face edge. The longer edge is stored as the length.", GH_ParamAccess.item);
            pManager.AddNumberParameter("Number", "No", "Optional. Leave empty and Enter uses Next. Wire a number to replace that scrap.", GH_ParamAccess.item);

            for (int i = 0; i < pManager.ParamCount; i++)
            {
                pManager[i].Optional = true;
                pManager[i].WireDisplay = GH_ParamWireDisplay.faint;
            }
        }


        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Free", "F", "Boards that have not been used in a column yet. Connect this to Hold Stock.", GH_ParamAccess.list);
            pManager.AddNumberParameter("Next", "N", "The number to write on the next board you measure.", GH_ParamAccess.item);

            for (int i = 0; i < pManager.ParamCount; i++)
                pManager[i].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string path = null;
            DA.GetData(2, ref path);
            _file = string.IsNullOrWhiteSpace(path) ? null : path;

            if (_records.Count == 0 && !_loadedFile && _file != null && File.Exists(_file))
            {
                LoadCsv(_file);
                _loadedFile = true;
            }

            List<object> seed = new List<object>();
            if (DA.GetDataList(1, seed))
            {
                for (int i = 0; i < seed.Count; i++)
                {
                    Offcut offcut = Unwrap(seed[i]);
                    if (offcut == null)
                        continue;
                    if (Find(offcut.Index) == null)
                    {
                        _records.Add(Copy(offcut, false));
                        SaveCsv();
                    }
                }
            }

            object added = null;
            if (DA.GetData(0, ref added))
            {
                Offcut offcut = Unwrap(added);
                if (offcut != null)
                    Upsert(offcut);
            }

            _manualReady = false;
            double thickness = 0;
            double width = 0;
            double length = 0;
            if (DA.GetData(3, ref thickness) & DA.GetData(4, ref width) & DA.GetData(5, ref length))
            {
                _thickness = thickness;
                _width = width;
                _length = length;
                _manualReady = true;
            }

            double number = 0;
            _numberWired = Params.Input[6].SourceCount > 0 && DA.GetData(6, ref number);
            if (_numberWired)
                _number = number;

            List<Offcut_GH> free = new List<Offcut_GH>();
            int used = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (_records[i].Used)
                {
                    used++;
                    continue;
                }

                free.Add(new Offcut_GH(ToOffcut(_records[i])));
            }

            double next = NextIndex();
            DA.SetDataList(0, free);
            DA.SetData(1, next);

            if (!string.IsNullOrEmpty(_buttonNote))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, _buttonNote);
                _buttonNote = null;
            }

            Message = free.Count + " free";
            AddRuntimeMessage(GH_RuntimeMessageLevel.Remark,
                free.Count + " free, " + used + " used. Next number is " + next.ToString("0") + ".");
        }


        public string CommitClaim(List<double> indexes)
        {
            if (indexes == null || indexes.Count == 0)
                return "Nothing to claim.";

            int marked = 0;
            int already = 0;
            int missing = 0;
            List<double> batch = new List<double>();
            for (int i = 0; i < indexes.Count; i++)
            {
                Record record = Find(indexes[i]);
                if (record == null)
                {
                    missing++;
                    continue;
                }

                if (record.Used)
                {
                    already++;
                    continue;
                }

                record.Used = true;
                batch.Add(record.Index);
                marked++;
            }

            if (marked > 0)
            {
                _history.Add(batch);
                SaveCsv();
            }

            int free = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (!_records[i].Used)
                    free++;
            }

            _buttonNote = ClaimNote(marked, already, missing, free);
            Message = free + " free";
            return _buttonNote;
        }


        public string ReleaseClaim(List<double> indexes)
        {
            if (indexes == null || indexes.Count == 0)
                return "Nothing to release.";

            int released = 0;
            int missing = 0;
            for (int i = 0; i < indexes.Count; i++)
            {
                Record record = Find(indexes[i]);
                if (record == null)
                {
                    missing++;
                    continue;
                }

                if (!record.Used)
                    continue;
                record.Used = false;
                released++;
            }

            if (released > 0)
                SaveCsv();

            int free = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (!_records[i].Used)
                    free++;
            }

            _buttonNote = ReleaseNote(released, missing, free);
            Message = free + " free";
            return _buttonNote;
        }


        public void EnterManual()
        {
            double thickness;
            double width;
            double length;
            if (!ReadNumber(Params.Input[3], out thickness)
                || !ReadNumber(Params.Input[4], out width)
                || !ReadNumber(Params.Input[5], out length)
                || thickness <= 0 || width <= 0 || length <= 0)
            {
                _buttonNote = "Set thickness, width, and length, then press Enter.";
                return;
            }

            _thickness = thickness;
            _width = width;
            _length = length;
            _manualReady = true;

            double wiredNumber = 0;
            bool numberWired = Params.Input[6].SourceCount > 0 && ReadNumber(Params.Input[6], out wiredNumber);
            _numberWired = numberWired;
            if (numberWired)
                _number = wiredNumber;

            double index = _numberWired ? _number : NextIndex();
            if (index <= 0)
            {
                _buttonNote = "The scrap number has to be 1 or more.";
                return;
            }

            double y = Math.Min(_width, _length);
            double z = Math.Max(_width, _length);
            bool replaced = Find(index) != null;
            Upsert(new Offcut(index, _thickness, y, z));
            _buttonNote = (replaced ? "Replaced " : "Stored ")
                + index.ToString("0")
                + " at " + _thickness.ToString("0.###")
                + " x " + y.ToString("0.###")
                + " x " + z.ToString("0.###") + " in.";

            int free = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (!_records[i].Used)
                    free++;
            }

            Message = free + " free";
        }


        static string ClaimNote(int marked, int already, int missing, int free)
        {
            List<string> parts = new List<string>();
            if (marked > 0)
                parts.Add(Boards(marked) + " used");
            if (already > 0)
                parts.Add(Boards(already) + (already == 1 ? " was already used" : " were already used"));
            if (missing > 0)
                parts.Add(Boards(missing) + (missing == 1 ? " is not in the bank" : " are not in the bank"));
            if (parts.Count == 0)
                parts.Add("No boards were used");
            parts.Add(free + " still free");
            return string.Join(". ", parts) + ".";
        }


        static string ReleaseNote(int released, int missing, int free)
        {
            List<string> parts = new List<string>();
            if (released > 0)
                parts.Add(Boards(released) + " back in the pile");
            if (missing > 0)
                parts.Add(Boards(missing) + (missing == 1 ? " is not in the bank" : " are not in the bank"));
            if (parts.Count == 0)
                parts.Add("Those boards were already free");
            parts.Add(free + " still free");
            return string.Join(". ", parts) + ".";
        }


        static string Boards(int count)
        {
            return count + (count == 1 ? " board" : " boards");
        }


        public string UndoLast()
        {
            if (_history.Count == 0)
                return "Nothing to undo.";

            List<double> batch = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            int restored = 0;
            for (int i = 0; i < batch.Count; i++)
            {
                Record record = Find(batch[i]);
                if (record == null || !record.Used)
                    continue;
                record.Used = false;
                restored++;
            }

            if (restored > 0)
                SaveCsv();

            int free = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (!_records[i].Used)
                    free++;
            }

            _buttonNote = restored == 0
                ? "Nothing to undo."
                : Boards(restored) + " back in the pile. " + free + " still free.";
            Message = free + " free";
            return _buttonNote;
        }


        public override bool Write(GH_IWriter writer)
        {
            writer.SetInt32("BankCount", _records.Count);
            for (int i = 0; i < _records.Count; i++)
            {
                writer.SetDouble("I" + i, _records[i].Index);
                writer.SetDouble("X" + i, _records[i].X);
                writer.SetDouble("Y" + i, _records[i].Y);
                writer.SetDouble("Z" + i, _records[i].Z);
                writer.SetBoolean("U" + i, _records[i].Used);
            }

            writer.SetInt32("HistoryCount", _history.Count);
            for (int h = 0; h < _history.Count; h++)
            {
                writer.SetInt32("H" + h + "N", _history[h].Count);
                for (int j = 0; j < _history[h].Count; j++)
                    writer.SetDouble("H" + h + "I" + j, _history[h][j]);
            }

            return base.Write(writer);
        }


        public override bool Read(GH_IReader reader)
        {
            _records.Clear();
            int count = 0;
            reader.TryGetInt32("BankCount", ref count);
            for (int i = 0; i < count; i++)
            {
                Record record = new Record();
                reader.TryGetDouble("I" + i, ref record.Index);
                reader.TryGetDouble("X" + i, ref record.X);
                reader.TryGetDouble("Y" + i, ref record.Y);
                reader.TryGetDouble("Z" + i, ref record.Z);
                reader.TryGetBoolean("U" + i, ref record.Used);
                _records.Add(record);
            }

            _history.Clear();
            int batches = 0;
            reader.TryGetInt32("HistoryCount", ref batches);
            for (int h = 0; h < batches; h++)
            {
                int n = 0;
                reader.TryGetInt32("H" + h + "N", ref n);
                List<double> batch = new List<double>();
                for (int j = 0; j < n; j++)
                {
                    double index = 0;
                    reader.TryGetDouble("H" + h + "I" + j, ref index);
                    batch.Add(index);
                }
                _history.Add(batch);
            }

            _loadedFile = count > 0;
            return base.Read(reader);
        }


        static bool ReadNumber(IGH_Param param, out double value)
        {
            value = 0;
            if (param == null)
                return false;

            param.CollectData();
            if (param.VolatileData == null || param.VolatileData.DataCount == 0)
                return false;

            foreach (object item in param.VolatileData.AllData(true))
            {
                if (GH_Convert.ToDouble(item, out value, GH_Conversion.Both))
                    return true;
            }

            return false;
        }


        void Upsert(Offcut offcut)
        {
            Record record = Find(offcut.Index);
            if (record == null)
            {
                _records.Add(Copy(offcut, false));
                SaveCsv();
                return;
            }

            if (record.X == offcut.X && record.Y == offcut.Y && record.Z == offcut.Z)
                return;

            record.X = offcut.X;
            record.Y = offcut.Y;
            record.Z = offcut.Z;
            SaveCsv();
        }


        Record Find(double index)
        {
            for (int i = 0; i < _records.Count; i++)
            {
                if (Math.Abs(_records[i].Index - index) < 0.001)
                    return _records[i];
            }

            return null;
        }


        public bool AllClaimed(IList<double> indexes)
        {
            if (indexes == null || indexes.Count == 0)
                return false;

            for (int i = 0; i < indexes.Count; i++)
            {
                Record record = Find(indexes[i]);
                if (record == null || !record.Used)
                    return false;
            }

            return true;
        }


        public double PeekNext()
        {
            return NextIndex();
        }


        double NextIndex()
        {
            double max = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                if (_records[i].Index > max)
                    max = _records[i].Index;
            }

            return max + 1;
        }


        static Record Copy(Offcut offcut, bool used)
        {
            return new Record
            {
                Index = offcut.Index,
                X = offcut.X,
                Y = offcut.Y,
                Z = offcut.Z,
                Used = used
            };
        }


        static Offcut ToOffcut(Record record)
        {
            return new Offcut(record.Index, record.X, record.Y, record.Z);
        }


        static Offcut Unwrap(object raw)
        {
            if (raw == null)
                return null;
            if (raw is GH_ObjectWrapper wrapper)
                raw = wrapper.Value;
            if (raw is Offcut_GH goo)
                return goo.Value;
            return raw as Offcut;
        }


        void LoadCsv(string path)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path);
            }
            catch (Exception ex)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Could not read the bank file. " + ex.Message);
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                    continue;

                string[] parts = line.Split(';');
                if (parts.Length < 4)
                    continue;

                double index, x, y, z;
                if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out index))
                    continue;
                if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x))
                    continue;
                if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                    continue;
                if (!double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    continue;

                bool used = false;
                if (parts.Length > 4)
                    used = parts[4].Trim() == "1";

                if (Find(index) == null)
                    _records.Add(new Record { Index = index, X = x, Y = y, Z = z, Used = used });
            }
        }


        void SaveCsv()
        {
            if (string.IsNullOrEmpty(_file))
                return;

            try
            {
                string directory = Path.GetDirectoryName(_file);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                List<string> lines = new List<string>();
                for (int i = 0; i < _records.Count; i++)
                {
                    Record record = _records[i];
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4}",
                        record.Index, record.X, record.Y, record.Z, record.Used ? 1 : 0));
                }

                File.WriteAllLines(_file, lines);
            }
            catch (Exception ex)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Could not write the bank file. " + ex.Message);
            }
        }


        public override GH_Exposure Exposure => GH_Exposure.primary;

        protected override System.Drawing.Bitmap Icon => Properties.Resources._24x24_StockBank;

        public override Guid ComponentGuid => new Guid("7B2E9C14-5A61-4D38-9F07-2C8A6E1B4D50");
    }


    public class StockBankAttributes : GH_ComponentAttributes
    {
        RectangleF _enter;
        bool _enterDown;
        bool _skipUp;


        public StockBankAttributes(StockBank_GH owner) : base(owner)
        {
        }


        protected override void Layout()
        {
            base.Layout();

            RectangleF inner = m_innerBounds;
            const float minWidth = 110f;
            if (inner.Width < minWidth)
            {
                float grow = minWidth - inner.Width;
                inner.X -= grow * 0.5f;
                inner.Width += grow;
                m_innerBounds = inner;
                LayoutInputParams(Owner, inner);
                LayoutOutputParams(Owner, inner);
            }

            RectangleF bounds = LayoutBounds(Owner, m_innerBounds);
            bounds.Height += 24f;
            Bounds = bounds;

            float gap = 3f;
            _enter = new RectangleF(Bounds.Left + gap, Bounds.Bottom - 18f - gap, Bounds.Width - gap * 2f, 18f);
        }


        public override void SetupTooltip(PointF point, GH_TooltipDisplayEventArgs e)
        {
            if (_enter.Contains(point))
            {
                e.Title = "Enter";
                e.Text = "Store one board from Thickness, Width, and Length.";
                e.Description = "The scrap number is Next, unless Number is wired. Write that number on the board.";
                return;
            }

            base.SetupTooltip(point, e);
        }


        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects)
                return;

            RectangleF box = _enter;
            if (_enterDown)
                box.Offset(1, 1);
            GH_Palette palette = _enterDown ? GH_Palette.Grey : GH_Palette.White;
            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(box, box, palette, "Enter");
            capsule.Render(graphics, _enterDown, false, false);
            capsule.Dispose();
        }


        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left && _enter.Contains(e.CanvasLocation))
            {
                _enterDown = true;
                sender.Refresh();
                return GH_ObjectResponse.Handled;
            }

            return base.RespondToMouseDown(sender, e);
        }


        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            bool pressed = _enterDown;
            _enterDown = false;

            if (_skipUp)
            {
                _skipUp = false;
                return GH_ObjectResponse.Handled;
            }

            if (e.Button == MouseButtons.Left && pressed && _enter.Contains(e.CanvasLocation))
            {
                StockBank_GH bank = (StockBank_GH)Owner;
                bank.EnterManual();
                bank.ExpireSolution(true);
                return GH_ObjectResponse.Handled;
            }

            sender.Refresh();
            return base.RespondToMouseUp(sender, e);
        }


        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button != MouseButtons.Left || !_enter.Contains(e.CanvasLocation))
                return base.RespondToMouseDoubleClick(sender, e);

            _enterDown = false;
            _skipUp = true;
            StockBank_GH bank = (StockBank_GH)Owner;
            bank.EnterManual();
            bank.ExpireSolution(true);
            return GH_ObjectResponse.Handled;
        }
    }
}
