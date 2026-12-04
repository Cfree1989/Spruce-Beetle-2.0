using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GH_IO.Serialization;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;


namespace SpruceBeetle.Create
{
    // Keeps the offcut list a column was packed from. Later seeds and claims do not change it.
    public class HoldStock_GH : GH_Component
    {
        class Piece
        {
            public double Index;
            public double X;
            public double Y;
            public double Z;
        }

        readonly List<Piece> _held = new List<Piece>();
        bool _haveHold;
        string _note;


        public HoldStock_GH()
          : base(SpruceBeetle.Ribbon.Name(9, "Hold Stock"), "Hold",
              "Saves the boards for one column. Use one Hold Stock for each column, so building the next column does not change this one.",
              "Spruce Beetle", SpruceBeetle.Ribbon.Stock)
        {
        }


        public override void CreateAttributes()
        {
            m_attributes = new HoldStockAttributes(this);
        }


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Free", "F", "Boards that are still available, from Stock Bank.", GH_ParamAccess.list);
            pManager[0].Optional = true;
            pManager[0].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Stock", "S", "The boards this column is built from. Connect this to Bond Column.", GH_ParamAccess.list);
            pManager[0].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void SolveInstance(IGH_DataAccess DA)
        {
            List<Piece> incoming = ReadInput(DA);
            if (!_haveHold && incoming.Count > 0)
            {
                Replace(incoming);
                _haveHold = true;
            }

            List<Offcut_GH> output = new List<Offcut_GH>();
            for (int i = 0; i < _held.Count; i++)
                output.Add(new Offcut_GH(new Offcut(_held[i].Index, _held[i].X, _held[i].Y, _held[i].Z)));

            DA.SetDataList(0, output);

            Message = StandingMessage();
            if (!string.IsNullOrEmpty(_note))
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, _note);
                _note = null;
            }
        }


        string StandingMessage()
        {
            int count = _held.Count;
            string boards = count == 1 ? "board" : "boards";
            StockBank_GH bank = BankOnFree();
            if (bank == null)
                return count + " " + boards + " saved";

            List<double> indexes = new List<double>(count);
            for (int i = 0; i < count; i++)
                indexes.Add(_held[i].Index);

            if (bank.AllClaimed(indexes))
                return count + " " + boards + " used";

            return count + " " + boards + " available";
        }


        StockBank_GH BankOnFree()
        {
            var stack = new Stack<IGH_Param>();
            var seen = new HashSet<Guid>();
            if (Params != null && Params.Input.Count > 0)
            {
                foreach (IGH_Param source in Params.Input[0].Sources)
                    stack.Push(source);
            }

            while (stack.Count > 0)
            {
                IGH_Param param = stack.Pop();
                if (param?.Attributes == null)
                    continue;

                IGH_Attributes top = param.Attributes.GetTopLevel;
                IGH_DocumentObject owner = top == null ? null : top.DocObject;
                if (owner is StockBank_GH upstream)
                    return upstream;

                GH_Component component = owner as GH_Component;
                if (component == null || !seen.Add(component.InstanceGuid))
                    continue;

                foreach (IGH_Param input in component.Params.Input)
                {
                    foreach (IGH_Param source in input.Sources)
                        stack.Push(source);
                }
            }

            return null;
        }


        public void Take()
        {
            List<Piece> incoming = ReadVolatile();
            if (incoming.Count == 0)
            {
                _note = "Nothing on Free to take.";
            }
            else
            {
                Replace(incoming);
                _haveHold = true;
                _note = "Took " + _held.Count + " scraps.";
            }

            Message = _note;
            Rhino.RhinoApp.WriteLine("Hold Stock: " + _note);
            ExpireSolution(false);
        }


        List<Piece> ReadInput(IGH_DataAccess DA)
        {
            List<object> raw = new List<object>();
            List<Piece> pieces = new List<Piece>();
            if (!DA.GetDataList(0, raw))
                return pieces;

            for (int i = 0; i < raw.Count; i++)
            {
                Offcut offcut = Unwrap(raw[i]);
                if (offcut != null)
                    pieces.Add(new Piece { Index = offcut.Index, X = offcut.X, Y = offcut.Y, Z = offcut.Z });
            }

            return pieces;
        }


        List<Piece> ReadVolatile()
        {
            List<Piece> pieces = new List<Piece>();
            if (Params == null || Params.Input.Count == 0 || Params.Input[0].VolatileData == null)
                return pieces;

            foreach (object raw in Params.Input[0].VolatileData.AllData(true))
            {
                Offcut offcut = Unwrap(raw);
                if (offcut != null)
                    pieces.Add(new Piece { Index = offcut.Index, X = offcut.X, Y = offcut.Y, Z = offcut.Z });
            }

            return pieces;
        }


        void Replace(List<Piece> pieces)
        {
            _held.Clear();
            _held.AddRange(pieces);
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


        public override bool Write(GH_IWriter writer)
        {
            writer.SetBoolean("HaveHold", _haveHold);
            writer.SetInt32("HoldCount", _held.Count);
            for (int i = 0; i < _held.Count; i++)
            {
                writer.SetDouble("I" + i, _held[i].Index);
                writer.SetDouble("X" + i, _held[i].X);
                writer.SetDouble("Y" + i, _held[i].Y);
                writer.SetDouble("Z" + i, _held[i].Z);
            }

            return base.Write(writer);
        }


        public override bool Read(GH_IReader reader)
        {
            _held.Clear();
            _haveHold = false;
            reader.TryGetBoolean("HaveHold", ref _haveHold);
            int count = 0;
            reader.TryGetInt32("HoldCount", ref count);
            for (int i = 0; i < count; i++)
            {
                Piece piece = new Piece();
                reader.TryGetDouble("I" + i, ref piece.Index);
                reader.TryGetDouble("X" + i, ref piece.X);
                reader.TryGetDouble("Y" + i, ref piece.Y);
                reader.TryGetDouble("Z" + i, ref piece.Z);
                _held.Add(piece);
            }

            return base.Read(reader);
        }


        public override GH_Exposure Exposure => GH_Exposure.primary;

        protected override Bitmap Icon => Properties.Resources._24x24_HoldStock;

        public override Guid ComponentGuid => new Guid("9E4C2A71-6B18-4F05-A3D2-8C7E15B04F63");
    }


    public class HoldStockAttributes : GH_ComponentAttributes
    {
        RectangleF _take;
        bool _down;


        public HoldStockAttributes(HoldStock_GH owner) : base(owner)
        {
        }


        protected override void Layout()
        {
            base.Layout();
            RectangleF original = Bounds;
            RectangleF bounds = original;
            const float minWidth = 90f;
            if (bounds.Width < minWidth)
                bounds.Width = minWidth;

            bounds.Height += 24;
            Bounds = bounds;

            float extraRight = Bounds.Right - original.Right;
            ShiftGrips(Owner.Params.Output, extraRight, 0f);

            float gap = 3f;
            float buttonHeight = 18f;
            _take = new RectangleF(Bounds.Left + gap, Bounds.Bottom - buttonHeight - gap, Bounds.Width - gap * 2f, buttonHeight);
        }


        static void ShiftGrips(System.Collections.Generic.IList<IGH_Param> parameters, float dx, float dy)
        {
            for (int i = 0; i < parameters.Count; i++)
            {
                IGH_Attributes attributes = parameters[i].Attributes;
                PointF pivot = attributes.Pivot;
                RectangleF box = attributes.Bounds;
                attributes.Pivot = new PointF(pivot.X + dx, pivot.Y + dy);
                attributes.Bounds = new RectangleF(box.X + dx, box.Y + dy, box.Width, box.Height);
            }
        }


        public override void SetupTooltip(PointF point, GH_TooltipDisplayEventArgs e)
        {
            if (_take.Contains(point))
            {
                e.Title = "Take";
                e.Text = "Load the boards that are still available into this column.";
                e.Description = "Press this when you start the column. If this column already has boards, they are replaced.";
                return;
            }

            base.SetupTooltip(point, e);
        }


        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects)
                return;

            RectangleF box = _take;
            if (_down)
                box.Offset(1, 1);
            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(box, box, _down ? GH_Palette.Grey : GH_Palette.White, "Take");
            capsule.Render(graphics, _down, false, false);
            capsule.Dispose();
        }


        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left && _take.Contains(e.CanvasLocation))
            {
                _down = true;
                sender.Refresh();
                return GH_ObjectResponse.Handled;
            }

            return base.RespondToMouseDown(sender, e);
        }


        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            bool pressed = _down;
            _down = false;
            if (e.Button == MouseButtons.Left && pressed && _take.Contains(e.CanvasLocation))
            {
                HoldStock_GH hold = (HoldStock_GH)Owner;
                sender.Document.ScheduleSolution(1, document => hold.Take());
                sender.Refresh();
                return GH_ObjectResponse.Handled;
            }

            sender.Refresh();
            return base.RespondToMouseUp(sender, e);
        }
    }
}
