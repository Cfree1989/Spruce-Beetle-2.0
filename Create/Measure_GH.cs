using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;


namespace SpruceBeetle.Create
{
    public class Measure_GH : GH_Component
    {
        MeasureWindow _window;
        Offcut _accepted;
        double _square = 16;
        double _thickness = 1.5;
        double _next = 1;
        string _readout = "Open the camera, butt a board into the corner, then Accept.";


        public Measure_GH()
          : base(SpruceBeetle.Ribbon.Name(8, "Measure"), "Measure",
              "Photograph a board butted into the framing square. Accept writes one Offcut under the number shown.",
              "Spruce Beetle", SpruceBeetle.Ribbon.Stock)
        {
        }


        public override void CreateAttributes()
        {
            m_attributes = new MeasureAttributes(this);
        }


        public double SquareInches => _square;
        public double Thickness => _thickness;
        public string Readout => _readout;


        public double DisplayNext()
        {
            if (Params != null && Params.Input.Count > 2 && Params.Input[2].SourceCount > 0)
                return _next;

            StockBank_GH bank = FindBank();
            if (bank != null)
                return bank.PeekNext();

            return _next;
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


        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddNumberParameter("Square", "Sq", "Inches of the long leg that are visible, from the corner to the last mark in the frame. Set once and check it against a taped board.", GH_ParamAccess.item, 16);
            pManager.AddNumberParameter("Thickness", "T", "Thickness of the pile in front of the camera. A top-down photo cannot see this.", GH_ParamAccess.item, 1.5);
            pManager.AddNumberParameter("Next", "N", "Optional. Leave unwired and the window reads Next from the Stock Bank on the canvas. Wire a number only to override it.", GH_ParamAccess.item, 1);
            pManager[2].Optional = true;

            for (int i = 0; i < pManager.ParamCount; i++)
                pManager[i].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddGenericParameter("Offcut", "Oc", "The board last accepted. Wire this to Stock Bank Add.", GH_ParamAccess.item);
            pManager[0].WireDisplay = GH_ParamWireDisplay.faint;
        }


        protected override void SolveInstance(IGH_DataAccess DA)
        {
            double square = 16;
            double thickness = 1.5;
            double next = 1;
            DA.GetData(0, ref square);
            DA.GetData(1, ref thickness);
            DA.GetData(2, ref next);

            _square = square;
            _thickness = thickness;
            _next = next;

            if (_window != null && !_window.IsDisposed)
                _window.PullFromComponent();

            if (_accepted == null)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, _readout);
                return;
            }

            DA.SetData(0, new Offcut_GH(_accepted));
            AddRuntimeMessage(GH_RuntimeMessageLevel.Remark,
                "Accepted " + _accepted.Index.ToString("0")
                + " at " + _accepted.X.ToString("0.00")
                + " x " + _accepted.Y.ToString("0.00")
                + " x " + _accepted.Z.ToString("0.00") + " in. Wire Oc to Bank Add.");
        }


        public void OpenWindow()
        {
            if (_window == null || _window.IsDisposed)
                _window = new MeasureWindow(this);

            _window.PullFromComponent();
            _window.Show();
            _window.BringToFront();
        }


        public void AcceptMeasurement(double planA, double planB)
        {
            if (_thickness <= 0)
            {
                _readout = "Set Thickness to the pile in front of the camera.";
                ExpireSolution(true);
                return;
            }

            if (planA <= 0 || planB <= 0)
            {
                _readout = "The board has no size yet.";
                ExpireSolution(true);
                return;
            }

            double width = Math.Min(planA, planB);
            double length = Math.Max(planA, planB);
            double index = DisplayNext();
            _accepted = new Offcut(index, _thickness, width, length);
            _readout = "Accepted scrap " + index.ToString("0") + ".";
            ExpireSolution(true);
        }


        public void SetReadout(string text)
        {
            _readout = text;
        }


        public override void RemovedFromDocument(GH_Document document)
        {
            if (_window != null && !_window.IsDisposed)
                _window.Close();
            base.RemovedFromDocument(document);
        }


        public override GH_Exposure Exposure => GH_Exposure.primary;

        protected override Bitmap Icon => Properties.Resources._24x24_Measure;

        public override Guid ComponentGuid => new Guid("3F8A1D62-C047-4E95-B17A-6D2E90C5A8B4");
    }


    public class MeasureAttributes : GH_ComponentAttributes
    {
        RectangleF _open;


        public MeasureAttributes(Measure_GH owner) : base(owner)
        {
        }


        protected override void Layout()
        {
            base.Layout();
            RectangleF bounds = Bounds;
            bounds.Height += 22;
            Bounds = bounds;
            _open = new RectangleF(Bounds.Left + 2, Bounds.Bottom - 20, Bounds.Width - 4, 18);
        }


        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects)
                return;

            GH_Capsule capsule = GH_Capsule.CreateTextCapsule(_open, _open, GH_Palette.Black, "Open");
            capsule.Render(graphics, false, false, false);
            capsule.Dispose();
        }


        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button == MouseButtons.Left && _open.Contains(e.CanvasLocation))
            {
                ((Measure_GH)Owner).OpenWindow();
                return GH_ObjectResponse.Handled;
            }

            return base.RespondToMouseDown(sender, e);
        }
    }


    public class MeasureWindow : Form
    {
        readonly Measure_GH _component;
        readonly PictureBox _picture;
        readonly ComboBox _cameras;
        readonly Label _numbers;
        readonly Label _status;
        readonly Label _exposureLabel;
        readonly Label _gainLabel;
        readonly TrackBar _exposure;
        readonly TrackBar _gain;
        readonly Timer _timer;
        VideoCaptureDevice _camera;
        Bitmap _frame;
        PointF[] _corners;
        BoardMeasure _measure;
        int _drag = -1;
        bool _holdCorners;
        // A new frame bumps _frameVersion. A new photo, camera, click or Detect bumps _sourceVersion, so an
        // answer still on its way for the old request is thrown away instead of drawn.
        int _frameVersion;
        int _sourceVersion;
        int _measuredVersion = -1;
        bool _busy;
        // A click on the board, in photo pixels. Kept for later webcam frames until Detect or a new picture.
        PointF? _pick;
        bool _tuneOnNextFrame;
        DateTime _settleStart;
        bool _syncingSliders;
        readonly Timer _sliderDelay;
        DateTime _lastFrame;
        bool _restartedStall;
        int _appliedExposure = int.MinValue;
        int _appliedGain = int.MinValue;
        CameraTune _tune;
        // Bumped by every open and stop, so a camera that finishes opening after the user moved on is dropped.
        int _cameraRequest;
        // Shared by every Measure window, so a reopened window waits for the last one's camera to let go.
        static Task _stopping = Task.FromResult(0);
        readonly System.Collections.Generic.List<Action> _beforeHandle = new System.Collections.Generic.List<Action>();
        // The newest camera frame not yet shown. Older ones are dropped, so a busy window thread cannot
        // pile up full-size copies in memory.
        readonly object _pendingLock = new object();
        Bitmap _pending;
        int _framePosted;


        public MeasureWindow(Measure_GH component)
        {
            _component = component;
            Text = "Measure";
            Width = 960;
            Height = 780;
            StartPosition = FormStartPosition.CenterScreen;

            _picture = new PictureBox();
            _picture.Dock = DockStyle.Fill;
            _picture.BackColor = Color.Black;
            _picture.SizeMode = PictureBoxSizeMode.Zoom;
            _picture.MouseDown += OnPictureDown;
            _picture.MouseMove += OnPictureMove;
            _picture.MouseUp += OnPictureUp;
            _picture.Paint += OnPicturePaint;

            Panel bar = new Panel();
            bar.Dock = DockStyle.Bottom;
            bar.Height = 168;

            _cameras = new ComboBox();
            _cameras.DropDownStyle = ComboBoxStyle.DropDownList;
            _cameras.Left = 8;
            _cameras.Top = 8;
            _cameras.Width = 280;
            _cameras.DisplayMember = "Name";
            _cameras.SelectedIndexChanged += OnCameraChanged;

            Button photo = new Button();
            photo.Text = "Open photo";
            photo.Left = 296;
            photo.Top = 7;
            photo.Width = 100;
            photo.Click += OnOpenPhoto;

            Button reset = new Button();
            reset.Text = "Detect";
            reset.Left = 404;
            reset.Top = 7;
            reset.Width = 80;
            reset.Click += delegate
            {
                _holdCorners = false;
                _pick = null;
                _sourceVersion++;
                _measuredVersion = -1;
                MeasureFrame();
            };

            Button accept = new Button();
            accept.Text = "Accept";
            accept.Left = 492;
            accept.Top = 7;
            accept.Width = 110;
            accept.Height = 23;
            accept.Click += OnAccept;

            Button cameraSettings = new Button();
            cameraSettings.Text = "Camera";
            cameraSettings.Left = 610;
            cameraSettings.Top = 7;
            cameraSettings.Width = 80;
            cameraSettings.Click += OnCameraSettings;

            // C920 exposure: more negative = darker. TrackBar min is left, so left = Darker.
            _exposureLabel = new Label();
            _exposureLabel.Left = 8;
            _exposureLabel.Top = 40;
            _exposureLabel.Width = 120;
            _exposureLabel.Height = 22;
            _exposureLabel.Text = "Exposure";
            _exposureLabel.TextAlign = ContentAlignment.MiddleLeft;

            _exposure = new TrackBar();
            _exposure.Left = 128;
            _exposure.Top = 34;
            _exposure.Width = 420;
            _exposure.Height = 30;
            _exposure.TickStyle = TickStyle.None;
            _exposure.Enabled = false;
            _exposure.Scroll += OnExposureScroll;

            Label darker = new Label();
            darker.Left = 128;
            darker.Top = 62;
            darker.Width = 48;
            darker.Height = 18;
            darker.Text = "Darker";

            Label brighter = new Label();
            brighter.Left = 500;
            brighter.Top = 62;
            brighter.Width = 56;
            brighter.Height = 18;
            brighter.Text = "Brighter";

            _gainLabel = new Label();
            _gainLabel.Left = 580;
            _gainLabel.Top = 40;
            _gainLabel.Width = 80;
            _gainLabel.Height = 22;
            _gainLabel.Text = "Gain";
            _gainLabel.TextAlign = ContentAlignment.MiddleLeft;

            _gain = new TrackBar();
            _gain.Left = 660;
            _gain.Top = 34;
            _gain.Width = 260;
            _gain.Height = 30;
            _gain.TickStyle = TickStyle.None;
            _gain.Enabled = false;
            _gain.Scroll += OnGainScroll;

            _numbers = new Label();
            _numbers.Left = 8;
            _numbers.Top = 88;
            _numbers.Width = 760;
            _numbers.Height = 22;
            _numbers.Font = new Font(Font.FontFamily, 11f, FontStyle.Bold);

            _status = new Label();
            _status.Left = 8;
            _status.Top = 112;
            _status.AutoSize = false;
            _status.Width = ClientSize.Width - 16;
            _status.Height = 48;
            _status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            bar.Controls.Add(_cameras);
            bar.Controls.Add(photo);
            bar.Controls.Add(reset);
            bar.Controls.Add(accept);
            bar.Controls.Add(cameraSettings);
            bar.Controls.Add(_exposureLabel);
            bar.Controls.Add(_exposure);
            bar.Controls.Add(darker);
            bar.Controls.Add(brighter);
            bar.Controls.Add(_gainLabel);
            bar.Controls.Add(_gain);
            bar.Controls.Add(_numbers);
            bar.Controls.Add(_status);

            Controls.Add(_picture);
            Controls.Add(bar);

            // Anchors are measured before the bar has its docked width, so place the sliders from
            // the bar's real width each time it changes: Exposure fills the left half, Gain the right.
            bar.Resize += delegate
            {
                int half = bar.ClientSize.Width / 2;
                _exposure.Width = Math.Max(120, half - _exposure.Left - 8);
                brighter.Left = _exposure.Right - brighter.Width;
                _gainLabel.Left = half + 8;
                _gain.Left = _gainLabel.Right;
                _gain.Width = Math.Max(120, bar.ClientSize.Width - _gain.Left - 8);
            };

            _sliderDelay = new Timer();
            _sliderDelay.Interval = 200;
            _sliderDelay.Tick += delegate { ApplySliders(); };

            FillCameras();

            _timer = new Timer();
            _timer.Interval = 250;
            _timer.Tick += delegate
            {
                RestartStalledCamera();
                MeasureFrame();
            };
            _timer.Start();
        }


        // The C920 can stop sending frames after a driver write or when another app grabs it.
        // The preview then goes black with no error, so restart the stream after a few silent seconds.
        // One restart only. Reopening a camera that has dropped off USB every few seconds keeps it wedged.
        void RestartStalledCamera()
        {
            if (_camera == null || (DateTime.Now - _lastFrame).TotalSeconds < 4)
                return;

            if (_restartedStall)
            {
                StopCamera();
                _status.Text = "Still no picture after a restart, so the camera was closed. Unplug it for 10 s, plug it back in, then pick it in the list.";
                return;
            }

            OnCameraChanged(null, EventArgs.Empty);
            _restartedStall = true;
            _status.Text = "No picture from the camera for 4 s, so it was restarted once.";
        }


        public void PullFromComponent()
        {
            if (IsDisposed)
                return;
            ShowNumbers(null);
        }


        void FillCameras()
        {
            _cameras.Items.Clear();
            try
            {
                FilterInfoCollection devices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                for (int i = 0; i < devices.Count; i++)
                    _cameras.Items.Add(devices[i]);
            }
            catch (Exception ex)
            {
                _status.Text = "No camera list. " + ex.Message;
            }

            if (_cameras.Items.Count > 0)
                _cameras.SelectedIndex = 0;
            else
                _status.Text = "No camera found. Use Open photo.";
        }


        // Opening, stopping and every driver call run off the window thread. This window lives on Rhino's
        // own thread, so a camera that hangs in its driver would otherwise freeze Rhino.
        void OnCameraChanged(object sender, EventArgs e)
        {
            FilterInfo device = _cameras.SelectedItem as FilterInfo;
            if (device == null)
                return;

            if (sender != null)
                _restartedStall = false;
            Task stopping = StopCamera();
            _holdCorners = false;
            _pick = null;
            _sourceVersion++;
            int request = ++_cameraRequest;
            DisableSliders();
            _status.Text = "Opening " + device.Name + "...";

            Task.WhenAny(stopping, Task.Delay(3000)).ContinueWith(delegate
            {
                if (!stopping.IsCompleted)
                {
                    OnUi(delegate
                    {
                        if (request == _cameraRequest)
                            _status.Text = "The last camera did not stop. Unplug it for 10 s, plug it back in, then pick it in the list.";
                    });
                    return;
                }

                VideoCaptureDevice camera;
                VideoCapabilities size;
                try
                {
                    camera = new VideoCaptureDevice(device.MonikerString);
                    size = PickResolution(camera);
                    if (size != null)
                        camera.VideoResolution = size;
                }
                catch (Exception ex)
                {
                    OnUi(delegate
                    {
                        if (request == _cameraRequest)
                            _status.Text = "Could not open " + device.Name + ". " + ex.Message;
                    });
                    return;
                }

                OnUi(delegate { StartCamera(request, device, camera, size); });
            });
        }


        // Largest size that still runs at 15 fps or more, capped at 1920 x 1080. The C920's larger sizes are
        // uncompressed at a few frames a second and load a USB 2.0 link far harder.
        static VideoCapabilities PickResolution(VideoCaptureDevice camera)
        {
            const long MaxPixels = 1920L * 1080L;
            VideoCapabilities best = null;
            int bestRank = -1;
            foreach (VideoCapabilities option in camera.VideoCapabilities)
            {
                long pixels = (long)option.FrameSize.Width * option.FrameSize.Height;
                bool smooth = option.AverageFrameRate >= 15;
                int rank = (smooth ? 2 : 0) + (pixels <= MaxPixels ? 1 : 0);
                if (best == null || rank > bestRank
                    || (rank == bestRank && pixels > (long)best.FrameSize.Width * best.FrameSize.Height))
                {
                    best = option;
                    bestRank = rank;
                }
            }

            return best;
        }


        void StartCamera(int request, FilterInfo device, VideoCaptureDevice camera, VideoCapabilities size)
        {
            if (request != _cameraRequest || IsDisposed)
            {
                Task.Run(delegate
                {
                    try
                    {
                        camera.SignalToStop();
                    }
                    catch (Exception)
                    {
                    }
                });
                return;
            }

            _camera = camera;
            _tune = new CameraTune(device.MonikerString);
            _tuneOnNextFrame = false;
            _settleStart = DateTime.MinValue;
            _lastFrame = DateTime.Now;
            _camera.NewFrame += OnNewFrame;
            _camera.PlayingFinished += OnPlayingFinished;
            _camera.Start();

            string opened = device.Name + (size == null
                ? "."
                : " at " + size.FrameSize.Width + " x " + size.FrameSize.Height + ", " + size.AverageFrameRate + " fps.");
            _status.Text = opened;

            CameraTune tune = _tune;
            tune.Post(delegate (CameraTune t)
            {
                string note;
                bool saved = t.ApplySaved(out note);
                if (!saved)
                    t.AllowAuto();
                CameraTune.Levels levels = t.Read();
                OnUi(delegate
                {
                    if (tune != _tune)
                        return;
                    ShowLevels(levels);
                    _tuneOnNextFrame = !saved;
                    _settleStart = DateTime.MinValue;
                    _status.Text = opened + " " + (saved ? note : "Settling exposure...");
                });
            });
        }


        void OnPlayingFinished(object sender, ReasonToFinishPlaying reason)
        {
            if (reason != ReasonToFinishPlaying.DeviceLost)
                return;

            OnUi(delegate
            {
                if (sender != _camera)
                    return;
                StopCamera();
                _status.Text = "The camera disconnected. Plug it straight into the PC, then pick it in the list.";
            });
        }


        // The camera is opened from the constructor, so background work can finish before the window has a
        // handle. Hold those calls until it does instead of dropping them.
        void OnUi(Action action)
        {
            lock (_beforeHandle)
            {
                if (IsDisposed)
                    return;
                if (!IsHandleCreated)
                {
                    _beforeHandle.Add(action);
                    return;
                }
            }

            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
                // The window closed.
            }
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Action[] waiting;
            lock (_beforeHandle)
            {
                waiting = _beforeHandle.ToArray();
                _beforeHandle.Clear();
            }

            foreach (Action action in waiting)
                BeginInvoke(action);
        }


        void OnCameraSettings(object sender, EventArgs e)
        {
            if (_camera == null)
            {
                _status.Text = "Open the camera first.";
                return;
            }

            try
            {
                _camera.DisplayPropertyPage(Handle);
                RequestLevels();
            }
            catch (Exception ex)
            {
                _status.Text = "This camera has no settings page. " + ex.Message;
            }
        }


        // Each driver write stalls the preview, so slider moves wait until the drag pauses.
        void OnExposureScroll(object sender, EventArgs e)
        {
            if (_syncingSliders)
                return;
            _exposureLabel.Text = ExposureText(_exposure.Value);
            _tuneOnNextFrame = false;
            _sliderDelay.Stop();
            _sliderDelay.Start();
        }


        void OnGainScroll(object sender, EventArgs e)
        {
            if (_syncingSliders)
                return;
            _gainLabel.Text = "Gain " + _gain.Value;
            _tuneOnNextFrame = false;
            _sliderDelay.Stop();
            _sliderDelay.Start();
        }


        void ApplySliders()
        {
            _sliderDelay.Stop();
            CameraTune tune = _tune;
            if (tune == null)
                return;

            int exposure = _exposure.Value;
            int gain = _gain.Value;
            bool setExposure = _exposure.Enabled && exposure != _appliedExposure;
            bool setGain = _gain.Enabled && gain != _appliedGain;
            if (!setExposure && !setGain)
                return;
            _appliedExposure = exposure;
            _appliedGain = gain;

            tune.Post(delegate (CameraTune t)
            {
                bool ok = true;
                if (setExposure)
                    ok &= t.SetExposure(exposure);
                if (setGain)
                    ok &= t.SetGain(gain);
                if (ok)
                    CameraTune.Save(t.Moniker, exposure, gain);
                OnUi(delegate
                {
                    if (tune != _tune)
                        return;
                    if (!ok)
                        _status.Text = "Could not change this camera's exposure or gain.";
                    else if (exposure < CameraTune.ShortestSteadyExposure)
                        _status.Text = "Saved. Exposure shorter than 1/120 s shows the light flicker as bands. Use Gain to darken.";
                    else
                        _status.Text = "Saved exposure " + exposure + ", gain " + gain + ".";
                });
            });
        }


        static string ExposureText(int value)
        {
            return "Exposure " + value + (value < CameraTune.ShortestSteadyExposure ? " (bands)" : "");
        }


        void RequestLevels()
        {
            CameraTune tune = _tune;
            if (tune == null)
            {
                DisableSliders();
                return;
            }

            tune.Post(delegate (CameraTune t)
            {
                CameraTune.Levels levels = t.Read();
                OnUi(delegate
                {
                    if (tune == _tune)
                        ShowLevels(levels);
                });
            });
        }


        void DisableSliders()
        {
            _exposure.Enabled = false;
            _gain.Enabled = false;
            _exposureLabel.Text = "Exposure";
            _gainLabel.Text = "Gain";
        }


        void ShowLevels(CameraTune.Levels levels)
        {
            _syncingSliders = true;
            try
            {
                if (levels.HasExposure)
                {
                    _exposure.Minimum = levels.ExposureMin;
                    _exposure.Maximum = levels.ExposureMax;
                    _exposure.Value = levels.Exposure;
                    _exposure.Enabled = true;
                    _appliedExposure = levels.Exposure;
                    _exposureLabel.Text = ExposureText(levels.Exposure);
                }
                else
                {
                    _exposure.Enabled = false;
                    _exposureLabel.Text = "Exposure";
                }

                if (levels.HasGain)
                {
                    _gain.Minimum = levels.GainMin;
                    _gain.Maximum = levels.GainMax;
                    _gain.Value = levels.Gain;
                    _gain.Enabled = true;
                    _appliedGain = levels.Gain;
                    _gainLabel.Text = "Gain " + levels.Gain;
                }
                else
                {
                    _gain.Enabled = false;
                    _gainLabel.Text = "Gain";
                }
            }
            finally
            {
                _syncingSliders = false;
            }
        }


        // Camera thread. Keep only the newest frame and post at most one hand-off to the window at a time.
        void OnNewFrame(object sender, NewFrameEventArgs e)
        {
            Bitmap copy = (Bitmap)e.Frame.Clone();
            Bitmap dropped;
            lock (_pendingLock)
            {
                dropped = _pending;
                _pending = copy;
            }

            if (dropped != null)
                dropped.Dispose();

            if (System.Threading.Interlocked.Exchange(ref _framePosted, 1) == 1)
                return;

            if (IsDisposed || !IsHandleCreated)
            {
                System.Threading.Interlocked.Exchange(ref _framePosted, 0);
                return;
            }

            try
            {
                BeginInvoke(new Action(TakePendingFrame));
            }
            catch (InvalidOperationException)
            {
                System.Threading.Interlocked.Exchange(ref _framePosted, 0);
            }
        }


        void TakePendingFrame()
        {
            System.Threading.Interlocked.Exchange(ref _framePosted, 0);
            Bitmap copy;
            lock (_pendingLock)
            {
                copy = _pending;
                _pending = null;
            }

            if (copy == null)
                return;
            if (IsDisposed || _camera == null)
            {
                copy.Dispose();
                return;
            }

            _lastFrame = DateTime.Now;
            _restartedStall = false;
            if (_tuneOnNextFrame && _tune != null)
            {
                // About 1.5 s after the first frame, so auto can match the lights first.
                if (_settleStart == DateTime.MinValue)
                {
                    _settleStart = DateTime.Now;
                }
                else if ((DateTime.Now - _settleStart).TotalSeconds >= 1.5)
                {
                    _tuneOnNextFrame = false;
                    CameraTune tune = _tune;
                    FilterInfo device = _cameras.SelectedItem as FilterInfo;
                    string name = device != null ? device.Name : "Camera";
                    tune.Post(delegate (CameraTune t)
                    {
                        string note = t.ApplyShopDefaults();
                        CameraTune.Levels levels = t.Read();
                        OnUi(delegate
                        {
                            if (tune != _tune)
                                return;
                            ShowLevels(levels);
                            _status.Text = name + "  " + note;
                        });
                    });
                }
            }

            Bitmap previous = _frame;
            _frame = copy;
            _frameVersion++;
            if (previous != null)
                previous.Dispose();
            _picture.Invalidate();
        }


        void OnOpenPhoto(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.tif";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                StopCamera();
                DisableSliders();
                _holdCorners = false;
                _pick = null;
                Bitmap loaded;
                try
                {
                    // Copied into memory so the file is let go and a clone for measuring shares nothing with it.
                    using (Bitmap file = new Bitmap(dialog.FileName))
                        loaded = new Bitmap(file);
                }
                catch (Exception ex)
                {
                    _status.Text = "Could not open the photo. " + ex.Message;
                    return;
                }

                Bitmap previous = _frame;
                _frame = loaded;
                _frameVersion++;
                _sourceVersion++;
                _corners = null;
                _measure = null;
                if (previous != null)
                    previous.Dispose();
                _status.Text = "Measuring the photo...";
                MeasureFrame();
                _picture.Invalidate();
            }
        }


        // Runs off the window's thread so a large photo cannot freeze it. The timer calls this four times a
        // second, but a picture is only measured once, and only one measurement runs at a time.
        void MeasureFrame()
        {
            if (_busy)
                return;

            if (_frame == null || _holdCorners)
            {
                ShowNumbers(null);
                return;
            }

            if (_measuredVersion == _frameVersion)
                return;

            Bitmap shot = (Bitmap)_frame.Clone();
            int frameVersion = _frameVersion;
            int sourceVersion = _sourceVersion;
            double square = _component.SquareInches;
            double thickness = _component.Thickness;
            PointF? pick = _pick;
            _busy = true;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                BoardMeasure measured = null;
                string error = null;
                try
                {
                    measured = BoardMeasure.FromBitmap(shot, square, pick, thickness);
                }
                catch (Exception ex)
                {
                    error = ex.GetType().Name + ": " + ex.Message;
                }
                finally
                {
                    shot.Dispose();
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke(new Action(delegate { ShowMeasure(measured, error, frameVersion, sourceVersion); }));
                }
                catch (InvalidOperationException)
                {
                    // The window closed while measuring.
                }
            });
        }


        void ShowMeasure(BoardMeasure measured, string error, int frameVersion, int sourceVersion)
        {
            _busy = false;
            if (IsDisposed || sourceVersion != _sourceVersion)
                return;

            _measuredVersion = frameVersion;
            if (_holdCorners)
                return;

            if (error != null)
            {
                _status.Text = "Measuring failed. " + error;
                return;
            }

            _status.Text = measured.Message;
            if (!measured.Ok)
            {
                _corners = null;
                _picture.Invalidate();
                ShowNumbers(null);
                return;
            }

            _corners = measured.Corners;
            _measure = measured;
            ShowNumbers(measured);
            _picture.Invalidate();
        }


        void ShowNumbers(BoardMeasure measured)
        {
            string size = "no board";
            if (_corners != null && _measure != null)
            {
                double a;
                double b;
                _measure.PlanSize(_corners, out a, out b);
                size = Math.Min(a, b).ToString("0.00") + " in by " + Math.Max(a, b).ToString("0.00") + " in";
            }
            else if (measured != null && measured.Ok)
            {
                size = Math.Min(measured.PlanWidth, measured.PlanHeight).ToString("0.00")
                    + " in by "
                    + Math.Max(measured.PlanWidth, measured.PlanHeight).ToString("0.00")
                    + " in";
            }

            _numbers.Text = "Write  " + _component.DisplayNext().ToString("0")
                + "     thickness " + _component.Thickness.ToString("0.###")
                + "     " + size;
        }


        void OnAccept(object sender, EventArgs e)
        {
            if (_corners == null || _measure == null)
            {
                _status.Text = "Nothing to accept yet.";
                return;
            }

            double a;
            double b;
            _measure.PlanSize(_corners, out a, out b);
            double shown = _component.DisplayNext();
            _component.AcceptMeasurement(a, b);
            _status.Text = "Accepted scrap " + shown.ToString("0") + ". The bank takes it on Add.";
        }


        void OnPictureDown(object sender, MouseEventArgs e)
        {
            if (_frame == null || e.Button != MouseButtons.Left)
                return;

            // Measured on screen, so a large phone photo is as easy to grab as a small camera frame.
            int hit = -1;
            double best = 16 * 16;
            for (int i = 0; _corners != null && i < 4; i++)
            {
                Point onScreen = ToControl(_corners[i]);
                double dx = onScreen.X - e.X;
                double dy = onScreen.Y - e.Y;
                double d = dx * dx + dy * dy;
                if (d < best)
                {
                    best = d;
                    hit = i;
                }
            }

            if (hit >= 0)
            {
                _drag = hit;
                _holdCorners = true;
                return;
            }

            // Anywhere else: measure the board under the click.
            _pick = ToImage(e.Location);
            _holdCorners = false;
            _sourceVersion++;
            _measuredVersion = -1;
            _status.Text = "Measuring the board you clicked...";
            MeasureFrame();
        }


        void OnPictureMove(object sender, MouseEventArgs e)
        {
            if (_drag < 0)
                return;
            _corners[_drag] = ToImage(e.Location);
            ShowNumbers(null);
            _picture.Invalidate();
        }


        void OnPictureUp(object sender, MouseEventArgs e)
        {
            _drag = -1;
        }


        void OnPicturePaint(object sender, PaintEventArgs e)
        {
            if (_frame == null)
                return;

            e.Graphics.DrawImage(_frame, ImageDest(_frame.Width, _frame.Height));
            if (_corners == null)
                return;

            Point[] pts = new Point[4];
            for (int i = 0; i < 4; i++)
                pts[i] = ToControl(_corners[i]);

            using (Pen pen = new Pen(Color.Lime, 2))
            {
                e.Graphics.DrawPolygon(pen, pts);
            }

            for (int i = 0; i < 4; i++)
            {
                e.Graphics.FillEllipse(Brushes.Lime, pts[i].X - 5, pts[i].Y - 5, 10, 10);
            }
        }


        Rectangle ImageDest(int imageWidth, int imageHeight)
        {
            float ir = imageWidth / (float)imageHeight;
            float cr = _picture.Width / (float)Math.Max(1, _picture.Height);
            int dw;
            int dh;
            int ox;
            int oy;
            if (cr > ir)
            {
                dh = _picture.Height;
                dw = (int)(dh * ir);
                ox = (_picture.Width - dw) / 2;
                oy = 0;
            }
            else
            {
                dw = _picture.Width;
                dh = (int)(dw / ir);
                ox = 0;
                oy = (_picture.Height - dh) / 2;
            }

            return new Rectangle(ox, oy, dw, dh);
        }


        PointF ToImage(Point control)
        {
            if (_frame == null)
                return new PointF(control.X, control.Y);

            Rectangle dest = ImageDest(_frame.Width, _frame.Height);
            float x = (control.X - dest.X) / (float)dest.Width * _frame.Width;
            float y = (control.Y - dest.Y) / (float)dest.Height * _frame.Height;
            return new PointF(x, y);
        }


        Point ToControl(PointF image)
        {
            if (_frame == null)
                return Point.Round(image);

            Rectangle dest = ImageDest(_frame.Width, _frame.Height);
            int x = dest.X + (int)(image.X / _frame.Width * dest.Width);
            int y = dest.Y + (int)(image.Y / _frame.Height * dest.Height);
            return new Point(x, y);
        }


        // Waiting for a hung driver to let go never returns, so the wait happens off the window thread.
        // The returned task finishes once the old stream has really stopped.
        Task StopCamera()
        {
            _cameraRequest++;
            _sliderDelay.Stop();
            if (_tune != null)
            {
                _tune.Dispose();
                _tune = null;
            }

            VideoCaptureDevice camera = _camera;
            _camera = null;
            _tuneOnNextFrame = false;
            if (camera == null)
                return _stopping;

            camera.NewFrame -= OnNewFrame;
            camera.PlayingFinished -= OnPlayingFinished;
            _stopping = Task.Run(delegate
            {
                try
                {
                    camera.SignalToStop();
                    camera.WaitForStop();
                }
                catch (Exception)
                {
                }
            });
            return _stopping;
        }


        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _sliderDelay.Stop();
            StopCamera();
            lock (_pendingLock)
            {
                if (_pending != null)
                    _pending.Dispose();
                _pending = null;
            }

            if (_frame != null)
                _frame.Dispose();
            base.OnFormClosed(e);
        }
    }
}
