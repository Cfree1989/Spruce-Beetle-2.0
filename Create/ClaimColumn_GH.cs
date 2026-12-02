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


        public ClaimColumn_GH()
          : base("Claim Column", "Claim",
              "Marks the packed column's scrap numbers used in the Stock Bank. Release puts them back. This component has no output, so it does not loop.",
              "Spruce Beetle", "     Create")
        {
        }


        public override void CreateAttributes()
        {
            m_attributes = new ClaimColumnAttributes(this);
        }


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddGenericParameter("Offcuts", "Oc", "Packed Oc from Bond Column, before Label Offcut Numbers.", GH_ParamAccess.list);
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
                Message = _note;
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, _note);
                _note = null;
            }
            else
            {
                Message = _indexes.Count + " scraps";
            }

            AddRuntimeMessage(GH_RuntimeMessageLevel.Remark,
                _indexes.Count + " packed scrap(s). Press Claim or Release.");
        }


        public void Commit()
        {
            Report(FindBank(), true);
        }


        public void Release()
        {
            Report(FindBank(), false);
        }


        void Report(StockBank_GH bank, bool claim)
        {
            string note;
            if (bank == null)
                note = "No Stock Bank on the canvas.";
            else if (_indexes.Count == 0)
                note = "No packed scraps on Oc.";
            else if (claim)
                note = bank.CommitClaim(new List<double>(_indexes));
            else
                note = bank.ReleaseClaim(new List<double>(_indexes));

            _note = note;
            Message = note;
            Rhino.RhinoApp.WriteLine("Claim Column: " + note);
            ExpireSolution(true);
        }


        StockBank_GH FindBank()
        {
            GH_Document document = OnPingDocument();
            if (document == null)
                return null;

            StockBank_GH found = null;
            for (int i = 0; i < document.ObjectCount; i++)
            {
                StockBank_GH bank = document.Objects[i] as StockBank_GH;
                if (bank == null)
                    continue;
                if (found != null)
                    return found;
                found = bank;
            }

            return found;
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

        protected override Bitmap Icon => Properties.Resources._24x24_UpdateList;

        public override Guid ComponentGuid => new Guid("C5D19A47-2E80-4B16-8F3C-91A6D4E70B28");
    }


    public class ClaimColumnAttributes : GH_ComponentAttributes
    {
        RectangleF _claim;
        RectangleF _release;


        public ClaimColumnAttributes(ClaimColumn_GH owner) : base(owner)
        {
        }


        protected override void Layout()
        {
            base.Layout();
            RectangleF bounds = Bounds;
            const float minWidth = 110f;
            if (bounds.Width < minWidth)
            {
                float grow = minWidth - bounds.Width;
                bounds.X -= grow / 2f;
                bounds.Width = minWidth;
            }

            bounds.Height += 44;
            Bounds = bounds;

            float gap = 3f;
            float height = 18f;
            float left = Bounds.Left + gap;
            float width = Bounds.Width - gap * 2f;
            _release = new RectangleF(left, Bounds.Bottom - height - gap, width, height);
            _claim = new RectangleF(left, _release.Top - height - gap, width, height);
        }


        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects)
                return;

            DrawButton(graphics, _claim, "Claim");
            DrawButton(graphics, _release, "Release");
        }


        static void DrawButton(Graphics graphics, RectangleF bounds, string text)
        {
            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(bounds, bounds, GH_Palette.White, text);
            capsule.Render(graphics, false, false, false);
            capsule.Dispose();
        }


        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ClaimColumn_GH claim = (ClaimColumn_GH)Owner;
                if (_claim.Contains(e.CanvasLocation))
                {
                    claim.Commit();
                    return GH_ObjectResponse.Handled;
                }

                if (_release.Contains(e.CanvasLocation))
                {
                    claim.Release();
                    return GH_ObjectResponse.Handled;
                }
            }

            return base.RespondToMouseDown(sender, e);
        }
    }
}
