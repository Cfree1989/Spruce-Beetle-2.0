using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;
using Grasshopper.Kernel.Types;


namespace SpruceBeetle.Create
{
    // Separate from Stock Bank so Bond Column Oc can be claimed without a wire back into the bank.
    public class ClaimColumn_GH : GH_Component
    {
        readonly List<double> _indexes = new List<double>();
        string _note;
        string _shown;


        public string Shown => _shown;


        public ClaimColumn_GH()
          : base(SpruceBeetle.Ribbon.Name(10, "Claim Column"), "Claim",
              "Records that the boards in this column have been used, so the next column does not get them.",
              "Spruce Beetle", SpruceBeetle.Ribbon.Stock)
        {
        }


        public override void CreateAttributes()
        {
            m_attributes = new ClaimColumnAttributes(this);
        }


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Offcuts", "Oc", "The boards packed into this column. Connect this from Bond Column.", GH_ParamAccess.list);
            pManager[0].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
        }


        protected override void SolveInstance(IGH_DataAccess DA)
        {
            _indexes.Clear();
            List<object> raw = new List<object>();
            if (DA.GetDataList(0, raw))
            {
                for (int i = 0; i < raw.Count; i++)
                {
                    Offcut offcut = Unwrap(raw[i]);
                    if (offcut != null)
                        _indexes.Add(offcut.Index);
                }
            }

            if (!string.IsNullOrEmpty(_note))
            {
                _shown = _note;
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, _note);
                _note = null;
            }

            // The built-in caption is one line and clips a long sentence on both sides.
            Message = string.IsNullOrEmpty(_shown) ? _indexes.Count + " scraps" : null;

            AddRuntimeMessage(GH_RuntimeMessageLevel.Remark,
                _indexes.Count + " packed scrap(s). Press Claim or Release.");
        }


        public void Commit()
        {
            Report(true);
        }


        public void Undo()
        {
            ReadVolatile();
            StockBank_GH bank = FindUpstreamBank();
            string note = bank == null ? "No Stock Bank feeds this column." : bank.UndoLast();
            _note = note;
            _shown = note;
            Message = null;
            Rhino.RhinoApp.WriteLine("Claim Column: " + note);
            if (bank != null)
                bank.ExpireSolution(false);
            ExpireSolution(false);
        }


        public void Release()
        {
            Report(false);
        }


        void Report(bool claim)
        {
            ReadVolatile();
            StockBank_GH bank = FindUpstreamBank();
            string note;
            if (bank == null)
                note = "No Stock Bank feeds this column.";
            else if (_indexes.Count == 0)
                note = "No packed scraps on Oc.";
            else if (claim)
                note = bank.CommitClaim(new List<double>(_indexes));
            else
                note = bank.ReleaseClaim(new List<double>(_indexes));

            _note = note;
            _shown = note;
            Message = null;
            Rhino.RhinoApp.WriteLine("Claim Column: " + note);
            if (bank != null)
                bank.ExpireSolution(false);
            ExpireSolution(false);
        }


        void ReadVolatile()
        {
            _indexes.Clear();
            if (Params == null || Params.Input.Count == 0 || Params.Input[0].VolatileData == null)
                return;

            foreach (object raw in Params.Input[0].VolatileData.AllData(true))
            {
                Offcut offcut = Unwrap(raw);
                if (offcut != null)
                    _indexes.Add(offcut.Index);
            }
        }


        StockBank_GH FindUpstreamBank()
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

            StockBank_GH only = null;
            GH_Document document = OnPingDocument();
            if (document == null)
                return null;

            for (int i = 0; i < document.ObjectCount; i++)
            {
                StockBank_GH bank = document.Objects[i] as StockBank_GH;
                if (bank == null)
                    continue;
                if (only != null)
                    return null;
                only = bank;
            }

            return only;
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


        public override GH_Exposure Exposure => GH_Exposure.primary;

        protected override Bitmap Icon => Properties.Resources._24x24_ClaimColumn;

        public override Guid ComponentGuid => new Guid("C5D19A47-2E80-4B16-8F3C-91A6D4E70B28");
    }


    public class ClaimColumnAttributes : GH_ComponentAttributes
    {
        RectangleF _claim;
        RectangleF _undo;
        RectangleF _release;
        bool _claimDown;
        bool _undoDown;
        bool _releaseDown;


        public ClaimColumnAttributes(ClaimColumn_GH owner) : base(owner)
        {
        }


        protected override void Layout()
        {
            base.Layout();
            RectangleF bounds = Bounds;
            const float minWidth = 110f;
            if (bounds.Width < minWidth)
                bounds.Width = minWidth;

            bounds.Height += 66;
            Bounds = bounds;

            float gap = 3f;
            float height = 18f;
            float left = Bounds.Left + gap;
            float width = Bounds.Width - gap * 2f;
            _release = new RectangleF(left, Bounds.Bottom - height - gap, width, height);
            _undo = new RectangleF(left, _release.Top - height - gap, width, height);
            _claim = new RectangleF(left, _undo.Top - height - gap, width, height);
        }


        public override void SetupTooltip(PointF point, GH_TooltipDisplayEventArgs e)
        {
            if (_claim.Contains(point))
            {
                e.Title = "Claim";
                e.Text = "Record that this column's boards have been used.";
                e.Description = "The next column will not get these boards. This column stays as it is.";
                return;
            }

            if (_undo.Contains(point))
            {
                e.Title = "Undo";
                e.Text = "Undo the last time you pressed Claim.";
                e.Description = "Press it again to undo the one before that.";
                return;
            }

            if (_release.Contains(point))
            {
                e.Title = "Release";
                e.Text = "Make this column's boards available again.";
                e.Description = "This only affects the boards connected here.";
                return;
            }

            base.SetupTooltip(point, e);
        }


        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects)
                return;

            DrawButton(graphics, _claim, "Claim", _claimDown);
            DrawButton(graphics, _undo, "Undo", _undoDown);
            DrawButton(graphics, _release, "Release", _releaseDown);
            DrawNote(graphics, ((ClaimColumn_GH)Owner).Shown);
        }


        void DrawNote(Graphics graphics, string note)
        {
            if (string.IsNullOrEmpty(note))
                return;

            Font font = GH_FontServer.Standard;
            SizeF size = graphics.MeasureString(note, font);
            float width = size.Width + 22f;
            float height = Math.Max(18f, size.Height + 6f);
            RectangleF box = new RectangleF(
                Bounds.Left + (Bounds.Width - width) * 0.5f,
                Bounds.Bottom + 4f,
                width,
                height);
            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(box, box, GH_Palette.Black, note);
            capsule.Render(graphics, false, false, false);
            capsule.Dispose();
        }


        static void DrawButton(Graphics graphics, RectangleF bounds, string text, bool pressed)
        {
            RectangleF box = bounds;
            if (pressed)
                box.Offset(1, 1);
            GH_Palette palette = pressed ? GH_Palette.Grey : GH_Palette.White;
            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(box, box, palette, text);
            capsule.Render(graphics, pressed, false, false);
            capsule.Dispose();
        }


        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ClaimColumn_GH claim = (ClaimColumn_GH)Owner;
                if (_claim.Contains(e.CanvasLocation))
                {
                    _claimDown = true;
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }

                if (_undo.Contains(e.CanvasLocation))
                {
                    _undoDown = true;
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }

                if (_release.Contains(e.CanvasLocation))
                {
                    _releaseDown = true;
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }
            }

            return base.RespondToMouseDown(sender, e);
        }


        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            bool claimPressed = _claimDown;
            bool undoPressed = _undoDown;
            bool releasePressed = _releaseDown;
            _claimDown = false;
            _undoDown = false;
            _releaseDown = false;

            if (e.Button == MouseButtons.Left)
            {
                ClaimColumn_GH claim = (ClaimColumn_GH)Owner;
                if (claimPressed && _claim.Contains(e.CanvasLocation))
                {
                    sender.Document.ScheduleSolution(1, document => claim.Commit());
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }

                if (undoPressed && _undo.Contains(e.CanvasLocation))
                {
                    sender.Document.ScheduleSolution(1, document => claim.Undo());
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }

                if (releasePressed && _release.Contains(e.CanvasLocation))
                {
                    sender.Document.ScheduleSolution(1, document => claim.Release());
                    sender.Refresh();
                    return GH_ObjectResponse.Handled;
                }
            }

            sender.Refresh();
            return base.RespondToMouseUp(sender, e);
        }
    }
}
