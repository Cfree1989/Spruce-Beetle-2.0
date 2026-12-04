using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GH_IO.Serialization;
using Grasshopper.Kernel;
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


        public StockBank_GH()
          : base(SpruceBeetle.Ribbon.Name(1, "Stock Bank"), "Bank",
              "The list of all your boards. Boards stay in this list after you disconnect the file you loaded them from.",
              "Spruce Beetle", SpruceBeetle.Ribbon.Stock)
        {
        }


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Add", "A", "Connect a board you just measured. It is saved with the number written on it.", GH_ParamAccess.item);
            pManager.AddGenericParameter("Seed", "S", "Connect boards from a CSV file. A board already in the list is left as it is.", GH_ParamAccess.list);
            pManager.AddTextParameter("File", "F", "A CSV file of this list. The list is saved here when it changes, and the file is opened when the list is empty.", GH_ParamAccess.item);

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

            _buttonNote = "Claimed " + marked + ". Already claimed " + already + ". Not in the bank " + missing + ". " + free + " free.";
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

            _buttonNote = "Released " + released + ". Not in the bank " + missing + ". " + free + " free.";
            Message = free + " free";
            return _buttonNote;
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

            _buttonNote = "Undid " + restored + ". " + free + " free.";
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
}
