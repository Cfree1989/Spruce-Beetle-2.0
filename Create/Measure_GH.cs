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
        double _inputThickness = double.NaN;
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
            // The window's Thickness field can override the input per board. A new input value takes over again.
            if (thickness != _inputThickness)
            {
                _inputThickness = thickness;
                _thickness = thickness;
            }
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


        public void SetThickness(double thickness)
        {
            if (thickness > 0)
                _thickness = thickness;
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
        readonly Label _brightnessLabel;
        readonly TrackBar _exposure;
        readonly TrackBar _brightness;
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
        // Measure's own exposure search, stepped from camera frames: 0 off, 1 white balance and focus settling,
        // 2 metering the mat and stepping exposure and gain. Moving a slider stops it; Auto starts it again.
        int _autoPhase;
        DateTime _autoWait;
        int _autoExposure;
        int _autoGain;
        int _autoSteps;
        bool _autoPosted;
        string _autoColorNote;
        const int AutoMaxSteps = 16;
        bool _manual;
        bool _locked;
        Button _lockButton;
        // Lens model for the open camera; frames are straightened with it on the camera thread. In lens mode
        // raw frames go to the calibrator instead of the board measurement.
        volatile LensModel _lens;
        bool _lensMode;
        LensModel.Calibrator _calibrator;
        Button _lensButton;
        bool _pendingStraight;
        bool _frameStraight;
        NumericUpDown _thicknessBox;
        bool _syncingThickness;
        string _cameraNote = "";
        string _measureMessage = "";
        bool _steadyRunning;
        bool _steadyPending;
        bool _steadyPosted;
        readonly System.Collections.Generic.List<int[]> _steadyCandidates = new System.Collections.Generic.List<int[]>();
        int _steadyIndex;
        // One entry per reading: short side, long side, fitted edges; null when the board was missed.
        readonly System.Collections.Generic.List<double[]> _steadySamples = new System.Collections.Generic.List<double[]>();
        double _steadyClipped;
        DateTime _steadyWait;
        DateTime _steadyCooldown;
        double _steadyBestScore;
        double _steadyBestSpread;
        double _steadyAchieved;
        int[] _steadyBest;
        string _steadyWhy = "";
        const int SteadySamples = 8;
        const double JumpyInches = 0.05;
        // Recent live sizes (short, long) for the current board. The readout and Accept use their median,
        // so one noisy frame does not move the number.
        readonly System.Collections.Generic.List<double[]> _recent = new System.Collections.Generic.List<double[]>();
        int _recentVersion = -1;
        const int RecentCount = 10;
        // A reading this far from the median is a different board, so the history restarts.
        const double NewBoardInches = 0.75;
        bool _syncingSliders;
        readonly Timer _sliderDelay;
        DateTime _lastFrame;
        bool _restartedStall;
        int _appliedExposure = int.MinValue;
        int _appliedBrightness = int.MinValue;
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
            Button auto = new Button();
            auto.Text = "Auto";
            auto.Left = 698;
            auto.Top = 7;
            auto.Width = 60;
            auto.Click += delegate { StartAuto(); };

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

            _brightnessLabel = new Label();
            _brightnessLabel.Left = 580;
            _brightnessLabel.Top = 40;
            _brightnessLabel.Width = 110;
            _brightnessLabel.Height = 22;
            _brightnessLabel.Text = "Brightness";
            _brightnessLabel.TextAlign = ContentAlignment.MiddleLeft;

            _brightness = new TrackBar();
            _brightness.Left = 660;
            _brightness.Top = 34;
            _brightness.Width = 260;
            _brightness.Height = 30;
            _brightness.TickStyle = TickStyle.None;
            _brightness.Enabled = false;
            _brightness.Scroll += OnBrightnessScroll;

            Button check = new Button();
            check.Text = "Check";
            check.Left = 766;
            check.Top = 7;
            check.Width = 60;
            check.Click += OnCheck;

            _lensButton = new Button();
            _lensButton.Text = "Lens";
            _lensButton.Left = 834;
            _lensButton.Top = 7;
            _lensButton.Width = 60;
            _lensButton.Click += OnLens;

            _lockButton = new Button();
            _lockButton.Text = "Lock";
            _lockButton.Left = 900;
            _lockButton.Top = 7;
            _lockButton.Width = 56;
            _lockButton.Click += OnLock;

            Label thicknessLabel = new Label();
            thicknessLabel.Left = 8;
            thicknessLabel.Top = 90;
            thicknessLabel.Width = 64;
            thicknessLabel.Height = 20;
            thicknessLabel.Text = "Thickness";
            thicknessLabel.TextAlign = ContentAlignment.MiddleLeft;

            // Top face height scales the size, so a wrong thickness moves every reading. Set it for each board.
            _thicknessBox = new NumericUpDown();
            _thicknessBox.Left = 72;
            _thicknessBox.Top = 88;
            _thicknessBox.Width = 70;
            _thicknessBox.DecimalPlaces = 3;
            _thicknessBox.Increment = 0.0625m;
            _thicknessBox.Minimum = 0.125m;
            _thicknessBox.Maximum = 12m;
            _thicknessBox.Value = (decimal)Math.Max(0.125, Math.Min(12, component.Thickness));
            _thicknessBox.ValueChanged += OnThicknessChanged;

            _numbers = new Label();
            _numbers.Left = 152;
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
            bar.Controls.Add(auto);
            bar.Controls.Add(check);
            bar.Controls.Add(_lensButton);
            bar.Controls.Add(_lockButton);
            bar.Controls.Add(thicknessLabel);
            bar.Controls.Add(_thicknessBox);
            bar.Controls.Add(_exposureLabel);
            bar.Controls.Add(_exposure);
            bar.Controls.Add(darker);
            bar.Controls.Add(brighter);
            bar.Controls.Add(_brightnessLabel);
            bar.Controls.Add(_brightness);
            Button exposureDown = StepButton("\u2212", _exposure, -1, OnExposureScroll);
            Button exposureUp = StepButton("+", _exposure, 1, OnExposureScroll);
            Button brightnessDown = StepButton("\u2212", _brightness, -1, OnBrightnessScroll);
            Button brightnessUp = StepButton("+", _brightness, 1, OnBrightnessScroll);
            bar.Controls.Add(exposureDown);
            bar.Controls.Add(exposureUp);
            bar.Controls.Add(brightnessDown);
            bar.Controls.Add(brightnessUp);
            bar.Controls.Add(_numbers);
            bar.Controls.Add(_status);

            Controls.Add(_picture);
            Controls.Add(bar);

            // Anchors are measured before the bar has its docked width, so place the sliders from
            // the bar's real width each time it changes: Exposure fills the left half, Brightness the right.
            Action layoutSliders = delegate
            {
                int half = bar.ClientSize.Width / 2;
                exposureDown.Left = _exposureLabel.Right;
                _exposure.Left = exposureDown.Right + 2;
                _exposure.Width = Math.Max(120, half - _exposure.Left - exposureUp.Width - 10);
                exposureUp.Left = _exposure.Right + 2;
                darker.Left = _exposure.Left;
                brighter.Left = _exposure.Right - brighter.Width;

                _brightnessLabel.Left = half + 8;
                brightnessDown.Left = _brightnessLabel.Right;
                _brightness.Left = brightnessDown.Right + 2;
                _brightness.Width = Math.Max(120, bar.ClientSize.Width - _brightness.Left - brightnessUp.Width - 10);
                brightnessUp.Left = _brightness.Right + 2;
            };
            bar.Resize += delegate { layoutSliders(); };
            Load += delegate { layoutSliders(); };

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
            decimal thickness = (decimal)Math.Max(0.125, Math.Min(12, _component.Thickness));
            if (_thicknessBox.Value != thickness)
            {
                _syncingThickness = true;
                _thicknessBox.Value = thickness;
                _syncingThickness = false;
                _recent.Clear();
                _measuredVersion = -1;
            }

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
            _autoPhase = 0;
            _lastFrame = DateTime.Now;
            _camera.NewFrame += OnNewFrame;
            _camera.PlayingFinished += OnPlayingFinished;
            _camera.Start();

            _measureMessage = device.Name + (size == null
                ? "."
                : " at " + size.FrameSize.Width + " x " + size.FrameSize.Height + ", " + size.AverageFrameRate + " fps.");
            StartOrHold(device.MonikerString);

            if (size != null)
            {
                string moniker = device.MonikerString;
                int width = size.FrameSize.Width;
                int height = size.FrameSize.Height;
                Task.Run(delegate
                {
                    LensModel lens = LensModel.Load(moniker, width, height);
                    if (lens == null)
                        return;
                    OnUi(delegate
                    {
                        if (request != _cameraRequest)
                        {
                            lens.Dispose();
                            return;
                        }

                        _lens = lens;
                        _measureMessage += " Lens calibrated (" + lens.Views + " views).";
                        ShowStatus();
                    });
                });
            }
        }


        // Lock the camera's own auto modes and run Measure's exposure search on the mat.
        void StartAuto()
        {
            CameraTune tune = _tune;
            if (tune == null)
            {
                _status.Text = "Open the camera first.";
                return;
            }

            if (_locked)
                Unlock();
            _sliderDelay.Stop();
            _autoPhase = 0;
            _autoPosted = true;
            _autoExposure = CameraTune.ShortestSteadyExposure;
            _autoGain = 0;
            _autoSteps = 0;
            _autoColorNote = "";
            _manual = false;
            _steadyRunning = false;
            _steadyPending = false;
            SetCameraNote("Auto: settling white balance and focus...");
            tune.Post(delegate (CameraTune t)
            {
                t.StartSearch();
                CameraTune.Levels levels = t.Read();
                OnUi(delegate
                {
                    if (tune != _tune)
                        return;
                    ShowLevels(levels);
                    _autoPosted = false;
                    _autoPhase = 1;
                    _autoWait = DateTime.Now.AddSeconds(1.5);
                });
            });
        }


        // Called with each new camera frame while the search runs. Each change waits about half a second so
        // the frames that get metered were taken with the new setting.
        void StepAuto(Bitmap frame)
        {
            CameraTune tune = _tune;
            if (_autoPhase == 0 || _autoPosted || tune == null || DateTime.Now < _autoWait)
                return;

            if (_autoPhase == 1)
            {
                _autoPosted = true;
                tune.Post(delegate (CameraTune t)
                {
                    string note = t.LockColor();
                    OnUi(delegate
                    {
                        if (tune != _tune)
                            return;
                        _autoColorNote = note;
                        _autoPosted = false;
                        if (_autoPhase == 1)
                        {
                            _autoPhase = 2;
                            _autoWait = DateTime.Now.AddSeconds(0.5);
                        }
                    });
                });
                return;
            }

            double highlight;
            double clipped;
            MeterMat(frame, out highlight, out clipped);
            int exposure = _autoExposure;
            int gain = _autoGain;
            CameraTune.Verdict verdict = CameraTune.ExposureStep(highlight, clipped, ref exposure, ref gain);
            _autoSteps++;
            if (verdict == CameraTune.Verdict.Adjust && _autoSteps < AutoMaxSteps)
            {
                _autoExposure = exposure;
                _autoGain = gain;
                _autoPosted = true;
                SetCameraNote("Auto: mat at " + highlight.ToString("0") + ", "
                    + (clipped * 100).ToString("0.0") + " % clipped. Trying exposure " + exposure + ", gain " + gain + "...");
                tune.Post(delegate (CameraTune t)
                {
                    t.SetExposure(exposure);
                    t.SetGain(gain);
                    OnUi(delegate
                    {
                        if (tune != _tune)
                            return;
                        _autoPosted = false;
                        _autoWait = DateTime.Now.AddSeconds(0.5);
                    });
                });
                return;
            }

            _autoPhase = 0;
            string result = "Auto: exposure " + _autoExposure + ", gain " + _autoGain + ", mat at " + highlight.ToString("0")
                + ", " + (clipped * 100).ToString("0.0") + " % clipped. " + _autoColorNote;
            if (verdict == CameraTune.Verdict.TooBright)
                result += " Still too bright at the shortest shutter: dim, move or diffuse the lamps.";
            else if (verdict == CameraTune.Verdict.TooDark)
                result += " Still too dark at full gain: add light.";
            else if (verdict == CameraTune.Verdict.Adjust)
                result += " Stopped after " + AutoMaxSteps + " steps.";
            if (_autoExposure < CameraTune.ShortestSteadyExposure)
                result += " The light is strong enough that the shutter is shorter than 1/120 s, so expect flicker bands.";
            SetCameraNote(result.Trim());
            RequestLevels();
            _steadyPending = true;
            _steadyAchieved = 0;
        }


        // A slider move is the user taking over: Auto and the steadiness search stop until Auto is pressed.
        void StopTuning()
        {
            _manual = true;
            _autoPhase = 0;
            _steadyRunning = false;
            _steadyPending = false;
        }


        // Lock holds every picture setting as it is now: no Auto on open, no steadiness search, sliders off.
        // The held look is saved per camera and applied again when Measure opens. Unlock, or Auto, releases it.
        void OnLock(object sender, EventArgs e)
        {
            if (_locked)
            {
                Unlock();
                SetCameraNote("Unlocked. The picture stays as it is; press Auto to tune again.");
                return;
            }

            CameraTune tune = _tune;
            FilterInfo device = _cameras.SelectedItem as FilterInfo;
            if (tune == null || device == null)
            {
                _status.Text = "Open the camera first.";
                return;
            }

            StopTuning();
            SetLocked(true);
            int gain = _autoGain;
            string moniker = device.MonikerString;
            tune.Post(delegate (CameraTune t)
            {
                CameraTune.Held held = t.ReadHeld(gain);
                CameraTune.SaveHeld(moniker, held);
                OnUi(delegate
                {
                    if (tune == _tune)
                        SetCameraNote("Locked: " + held + ". Kept when Measure opens again. Unlock or Auto to change it.");
                });
            });
        }


        void Unlock()
        {
            FilterInfo device = _cameras.SelectedItem as FilterInfo;
            if (device != null)
                CameraTune.SaveHeld(device.MonikerString, null);
            SetLocked(false);
            RequestLevels();
        }


        void SetLocked(bool locked)
        {
            _locked = locked;
            _lockButton.Text = locked ? "Unlock" : "Lock";
            if (locked)
            {
                _exposure.Enabled = false;
                _brightness.Enabled = false;
            }
        }


        // On camera open: a held look is applied (twice, as the C920 can fall back to auto exposure while the
        // stream starts); otherwise Auto runs.
        void StartOrHold(string moniker)
        {
            CameraTune.Held held = CameraTune.LoadHeld(moniker);
            CameraTune tune = _tune;
            if (held == null || tune == null)
            {
                StartAuto();
                return;
            }

            StopTuning();
            SetLocked(true);
            _autoExposure = held.Exposure;
            _autoGain = held.Gain;
            SetCameraNote("Locked: " + held + ". Unlock or Auto to change it.");
            Action<CameraTune> apply = delegate (CameraTune t) { t.ApplyHeld(held); };
            tune.Post(apply);
            Task.Delay(1500).ContinueWith(delegate
            {
                OnUi(delegate
                {
                    if (tune == _tune && _locked)
                        tune.Post(apply);
                });
            });
        }


        // Camera tuning has its own line under the board reading, which is replaced on every measurement.
        void SetCameraNote(string note)
        {
            _cameraNote = note ?? "";
            ShowStatus();
        }


        void ShowStatus()
        {
            _status.Text = _cameraNote.Length == 0 ? _measureMessage : _measureMessage + "\n" + _cameraNote;
        }


        // Steadiness search (a setup step, after Auto). Each candidate exposure and gain near Auto's answer is
        // held while SteadySamples readings of the same board are taken; the score is the spread of those
        // readings (robust standard deviation of the short and long sides) plus penalties for missed
        // readings, unfitted edges and a clipped mat. The steadiest candidate is kept and the settings are
        // then held fixed. It runs once a board is in view after Auto, and again when readings of an
        // unmoved board spread wider than JumpyInches and twice the spread the last search reached.
        void StartSteady(string why)
        {
            CameraTune tune = _tune;
            if (tune == null || _autoPhase != 0 || _steadyRunning)
                return;

            _steadyPending = false;
            _steadyCandidates.Clear();
            int e = _autoExposure;
            int g = _autoGain;
            _steadyCandidates.Add(new[] { e, g });
            if (e - 1 >= CameraTune.ShortestExposure)
                _steadyCandidates.Add(new[] { e - 1, g });
            if (e + 1 <= CameraTune.LongestExposure)
                _steadyCandidates.Add(new[] { e + 1, g });
            if (g > 0)
            {
                _steadyCandidates.Add(new[] { e, g / 2 });
                _steadyCandidates.Add(new[] { e, Math.Min(255, g + g / 2 + 8) });
            }

            _steadyRunning = true;
            _steadyIndex = 0;
            _steadyBestScore = double.MaxValue;
            _steadyBest = _steadyCandidates[0];
            _steadyBestSpread = 0;
            _steadyWhy = why;
            ApplySteadyCandidate();
        }


        void ApplySteadyCandidate()
        {
            CameraTune tune = _tune;
            if (tune == null)
            {
                _steadyRunning = false;
                return;
            }

            int[] candidate = _steadyCandidates[_steadyIndex];
            _steadySamples.Clear();
            _steadyClipped = 0;
            _steadyPosted = true;
            SetCameraNote(_steadyWhy + " Steady: trying exposure " + candidate[0] + ", gain " + candidate[1]
                + " (" + (_steadyIndex + 1) + " of " + _steadyCandidates.Count + "). Keep the board still.");
            tune.Post(delegate (CameraTune t)
            {
                t.SetExposure(candidate[0]);
                t.SetGain(candidate[1]);
                OnUi(delegate
                {
                    if (tune != _tune)
                        return;
                    _steadyPosted = false;
                    _steadyWait = DateTime.Now.AddSeconds(0.7);
                });
            });
        }


        // One reading during the search; measured is null for a frame where the board was not found.
        void StepSteady(BoardMeasure measured)
        {
            if (!_steadyRunning || _steadyPosted || DateTime.Now < _steadyWait)
                return;

            if (measured != null)
            {
                double a;
                double b;
                measured.PlanSize(measured.Corners, out a, out b);
                _steadySamples.Add(new[] { Math.Min(a, b), Math.Max(a, b), measured.FittedEdges });
            }
            else
            {
                _steadySamples.Add(null);
            }

            if (_frame != null)
            {
                double highlight;
                double clipped;
                MeterMat(_frame, out highlight, out clipped);
                _steadyClipped = Math.Max(_steadyClipped, clipped);
            }

            if (_steadySamples.Count < SteadySamples)
                return;

            double spread;
            double score = SteadyScore(_steadySamples, _steadyClipped, out spread);
            if (score < _steadyBestScore)
            {
                _steadyBestScore = score;
                _steadyBest = _steadyCandidates[_steadyIndex];
                _steadyBestSpread = spread;
            }

            _steadyIndex++;
            if (_steadyIndex < _steadyCandidates.Count)
            {
                ApplySteadyCandidate();
                return;
            }

            FinishSteady();
        }


        static double SteadyScore(System.Collections.Generic.List<double[]> samples, double clipped, out double spread)
        {
            System.Collections.Generic.List<double> shortSides = new System.Collections.Generic.List<double>();
            System.Collections.Generic.List<double> longSides = new System.Collections.Generic.List<double>();
            double fitted = 0;
            foreach (double[] s in samples)
            {
                if (s == null)
                    continue;
                shortSides.Add(s[0]);
                longSides.Add(s[1]);
                fitted += s[2];
            }

            spread = double.MaxValue;
            if (shortSides.Count < samples.Count / 2)
                return 100;

            spread = Math.Max(RobustSigma(shortSides), RobustSigma(longSides));
            double missed = 1.0 - shortSides.Count / (double)samples.Count;
            double unfitted = 4.0 - fitted / shortSides.Count;
            return RobustSigma(shortSides) + RobustSigma(longSides)
                + 0.5 * missed + 0.02 * unfitted + (clipped > 0.05 ? clipped : 0);
        }


        // Median absolute deviation scaled to a standard deviation, so one wild reading does not dominate.
        static double RobustSigma(System.Collections.Generic.List<double> values)
        {
            if (values.Count < 2)
                return 0;
            double[] v = values.ToArray();
            Array.Sort(v);
            double median = v[v.Length / 2];
            double[] dev = new double[v.Length];
            for (int i = 0; i < v.Length; i++)
                dev[i] = Math.Abs(v[i] - median);
            Array.Sort(dev);
            return 1.4826 * dev[dev.Length / 2];
        }


        void FinishSteady()
        {
            _steadyRunning = false;
            CameraTune tune = _tune;
            int[] best = _steadyBest;
            _autoExposure = best[0];
            _autoGain = best[1];
            _steadyAchieved = _steadyBestSpread;
            _steadyCooldown = DateTime.Now.AddSeconds(30);
            _recent.Clear();
            string note = "Steady: kept exposure " + best[0] + ", gain " + best[1]
                + (_steadyBestScore >= 100
                    ? ". The board was not found often enough to compare settings."
                    : ", readings within \u00b1" + _steadyBestSpread.ToString("0.000") + " in (tried "
                        + _steadyCandidates.Count + " settings).");
            if (best[0] < CameraTune.ShortestSteadyExposure)
                note += " Shutter shorter than 1/120 s: expect flicker bands.";
            SetCameraNote(note);
            if (tune == null)
                return;
            tune.Post(delegate (CameraTune t)
            {
                t.SetExposure(best[0]);
                t.SetGain(best[1]);
                CameraTune.Levels levels = t.Read();
                OnUi(delegate
                {
                    if (tune == _tune)
                        ShowLevels(levels);
                });
            });
        }


        // After each good reading: start the search once a board is in view after Auto, or again when the
        // readings of an unmoved board have spread out.
        void WatchSteadiness()
        {
            if (_steadyRunning || _manual || _locked || _autoPhase != 0 || _tune == null)
                return;

            if (_steadyPending)
            {
                StartSteady("");
                return;
            }

            if (_recent.Count < RecentCount || DateTime.Now < _steadyCooldown)
                return;

            double spread = RecentSpread();
            if (spread > JumpyInches && spread > 2 * _steadyAchieved)
                StartSteady("Readings jumping \u00b1" + spread.ToString("0.00") + " in.");
        }


        double RecentSpread()
        {
            System.Collections.Generic.List<double> s = new System.Collections.Generic.List<double>();
            System.Collections.Generic.List<double> l = new System.Collections.Generic.List<double>();
            foreach (double[] r in _recent)
            {
                s.Add(r[0]);
                l.Add(r[1]);
            }

            return Math.Max(RobustSigma(s), RobustSigma(l));
        }


        // Brightness of the white mat: the middle 60 % of the frame, every 6th pixel. highlight is the
        // 95th-percentile luminance; clipped is the share of sampled pixels with any channel at 250 or more.
        static void MeterMat(Bitmap frame, out double highlight, out double clipped)
        {
            highlight = 0;
            clipped = 0;
            int x0 = frame.Width / 5;
            int x1 = frame.Width - x0;
            int y0 = frame.Height / 5;
            int y1 = frame.Height - y0;
            int[] histogram = new int[256];
            int count = 0;
            int clip = 0;
            Rectangle rect = new Rectangle(0, 0, frame.Width, frame.Height);
            System.Drawing.Imaging.BitmapData data = frame.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                byte[] row = new byte[data.Stride];
                for (int y = y0; y < y1; y += 6)
                {
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, data.Stride);
                    for (int x = x0; x < x1; x += 6)
                    {
                        int b = row[x * 3];
                        int g = row[x * 3 + 1];
                        int r = row[x * 3 + 2];
                        histogram[(r * 299 + g * 587 + b * 114) / 1000]++;
                        if (r >= 250 || g >= 250 || b >= 250)
                            clip++;
                        count++;
                    }
                }
            }
            finally
            {
                frame.UnlockBits(data);
            }

            if (count == 0)
                return;
            clipped = clip / (double)count;
            int target = (int)(0.95 * count);
            int seen = 0;
            for (int v = 0; v < 256; v++)
            {
                seen += histogram[v];
                if (seen >= target)
                {
                    highlight = v;
                    break;
                }
            }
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
            StopTuning();
            _sliderDelay.Stop();
            _sliderDelay.Start();
        }


        // One step per click, then the same path as a drag: label, debounce, write.
        Button StepButton(string text, TrackBar track, int step, EventHandler moved)
        {
            Button button = new Button();
            button.Text = text;
            button.Top = 36;
            button.Width = 26;
            button.Height = 24;
            button.Click += delegate
            {
                if (!track.Enabled)
                    return;
                int value = Math.Max(track.Minimum, Math.Min(track.Maximum, track.Value + step));
                if (value == track.Value)
                    return;
                track.Value = value;
                moved(track, EventArgs.Empty);
            };
            return button;
        }


        void OnBrightnessScroll(object sender, EventArgs e)
        {
            if (_syncingSliders)
                return;
            _brightnessLabel.Text = "Brightness " + _brightness.Value;
            StopTuning();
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
            int brightness = _brightness.Value;
            bool setExposure = _exposure.Enabled && exposure != _appliedExposure;
            bool setBrightness = _brightness.Enabled && brightness != _appliedBrightness;
            if (!setExposure && !setBrightness)
                return;
            _appliedExposure = exposure;
            _appliedBrightness = brightness;

            tune.Post(delegate (CameraTune t)
            {
                bool ok = true;
                if (setExposure)
                    ok &= t.SetExposure(exposure);
                if (setBrightness)
                    ok &= t.SetBrightness(brightness);
                OnUi(delegate
                {
                    if (tune != _tune)
                        return;
                    if (!ok)
                        _status.Text = "Could not change this camera's exposure or brightness.";
                    else if (exposure < CameraTune.ShortestSteadyExposure)
                        _status.Text = "Manual: exposure " + exposure + " is shorter than 1/120 s, so the light flicker shows as bands. Auto finds settings again.";
                    else
                        _status.Text = "Manual: exposure " + exposure + ", brightness " + brightness + ". Auto finds settings again.";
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
            _brightness.Enabled = false;
            _exposureLabel.Text = "Exposure";
            _brightnessLabel.Text = "Brightness";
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
                    _exposure.Enabled = !_locked;
                    _appliedExposure = levels.Exposure;
                    _exposureLabel.Text = ExposureText(levels.Exposure);
                }
                else
                {
                    _exposure.Enabled = false;
                    _exposureLabel.Text = "Exposure";
                }

                if (levels.HasBrightness)
                {
                    _brightness.Minimum = levels.BrightnessMin;
                    _brightness.Maximum = levels.BrightnessMax;
                    _brightness.Value = levels.Brightness;
                    _brightness.Enabled = !_locked;
                    _appliedBrightness = levels.Brightness;
                    _brightnessLabel.Text = "Brightness " + levels.Brightness;
                }
                else
                {
                    _brightness.Enabled = false;
                    _brightnessLabel.Text = "Brightness";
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
            bool straight = false;
            LensModel lens = _lens;
            if (lens != null && !_lensMode)
            {
                Bitmap straightened = lens.Straighten(copy);
                if (straightened != null)
                {
                    copy.Dispose();
                    copy = straightened;
                    straight = true;
                }
            }

            Bitmap dropped;
            lock (_pendingLock)
            {
                dropped = _pending;
                _pending = copy;
                _pendingStraight = straight;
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
            bool straight;
            lock (_pendingLock)
            {
                copy = _pending;
                straight = _pendingStraight;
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
            StepAuto(copy);

            Bitmap previous = _frame;
            _frame = copy;
            _frameStraight = straight;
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
                _frameStraight = false;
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

            if (_lensMode)
            {
                CalibrateFrame();
                return;
            }

            Bitmap shot = (Bitmap)_frame.Clone();
            int frameVersion = _frameVersion;
            int sourceVersion = _sourceVersion;
            double square = _component.SquareInches;
            double thickness = _component.Thickness;
            PointF? pick = _pick;
            LensModel lens = _lens;
            double[] intrinsics = _frameStraight && lens != null ? lens.Straightened : null;
            _busy = true;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                BoardMeasure measured = null;
                string error = null;
                try
                {
                    measured = BoardMeasure.FromBitmap(shot, square, pick, thickness, intrinsics);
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


        // Lens mode: offer the latest raw frame to the calibrator, off the window thread.
        void CalibrateFrame()
        {
            LensModel.Calibrator calibrator = _calibrator;
            if (calibrator == null || _frameStraight)
                return;

            Bitmap shot = (Bitmap)_frame.Clone();
            _measuredVersion = _frameVersion;
            _busy = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string note;
                try
                {
                    note = calibrator.TryAdd(shot);
                }
                catch (Exception ex)
                {
                    note = "Calibration error: " + ex.Message;
                }
                finally
                {
                    shot.Dispose();
                }

                OnUi(delegate
                {
                    _busy = false;
                    if (calibrator != _calibrator)
                        return;
                    SetCameraNote("Lens: " + note + " " + calibrator.Count + " of " + LensModel.Calibrator.Needed
                        + " views, " + calibrator.Tilted + " of " + LensModel.Calibrator.TiltedNeeded
                        + " tilted about 30 degrees. Cover the whole picture, corners too. Finish solves early (8 views, 5 tilted).");
                    if (calibrator.Count >= LensModel.Calibrator.Needed && calibrator.Tilted >= LensModel.Calibrator.TiltedNeeded)
                        SolveLens();
                });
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
                _measureMessage = "Measuring failed. " + error;
                ShowStatus();
                StepSteady(null);
                return;
            }

            _measureMessage = measured.Message;
            ShowStatus();
            if (!measured.Ok)
            {
                _corners = null;
                _picture.Invalidate();
                ShowNumbers(null);
                StepSteady(null);
                return;
            }

            _corners = measured.Corners;
            _measure = measured;
            Remember(measured, sourceVersion);
            StepSteady(measured);
            WatchSteadiness();
            ShowNumbers(measured);
            _picture.Invalidate();
        }


        void Remember(BoardMeasure measured, int sourceVersion)
        {
            if (_recentVersion != sourceVersion)
            {
                _recent.Clear();
                _recentVersion = sourceVersion;
            }

            double a;
            double b;
            measured.PlanSize(measured.Corners, out a, out b);
            double shortSide = Math.Min(a, b);
            double longSide = Math.Max(a, b);
            double medianShort;
            double medianLong;
            if (MedianSize(out medianShort, out medianLong)
                && (Math.Abs(shortSide - medianShort) > NewBoardInches || Math.Abs(longSide - medianLong) > NewBoardInches))
                _recent.Clear();

            _recent.Add(new[] { shortSide, longSide });
            if (_recent.Count > RecentCount)
                _recent.RemoveAt(0);
        }


        bool MedianSize(out double shortSide, out double longSide)
        {
            shortSide = 0;
            longSide = 0;
            int n = _recent.Count;
            if (n == 0)
                return false;

            double[] s = new double[n];
            double[] l = new double[n];
            for (int i = 0; i < n; i++)
            {
                s[i] = _recent[i][0];
                l[i] = _recent[i][1];
            }

            Array.Sort(s);
            Array.Sort(l);
            shortSide = n % 2 == 1 ? s[n / 2] : 0.5 * (s[n / 2 - 1] + s[n / 2]);
            longSide = n % 2 == 1 ? l[n / 2] : 0.5 * (l[n / 2 - 1] + l[n / 2]);
            return true;
        }


        // Dragged corners are the user's answer, so they are used as they stand. Otherwise the median of the
        // recent frames for this board.
        bool CurrentSize(out double shortSide, out double longSide, out int frames)
        {
            frames = 0;
            shortSide = 0;
            longSide = 0;
            if (_corners == null || _measure == null)
                return false;

            if (!_holdCorners && _recentVersion == _sourceVersion && MedianSize(out shortSide, out longSide))
            {
                frames = _recent.Count;
                return true;
            }

            double a;
            double b;
            _measure.PlanSize(_corners, out a, out b);
            shortSide = Math.Min(a, b);
            longSide = Math.Max(a, b);
            return true;
        }


        void ShowNumbers(BoardMeasure measured)
        {
            string size = "no board";
            double shortSide;
            double longSide;
            int frames;
            if (CurrentSize(out shortSide, out longSide, out frames))
            {
                size = shortSide.ToString("0.00") + " in by " + longSide.ToString("0.00") + " in"
                    + (frames > 1 ? "   (median of " + frames + ", \u00b1" + RecentSpread().ToString("0.00") + ")" : "");
            }
            else if (measured != null && measured.Ok)
            {
                size = Math.Min(measured.PlanWidth, measured.PlanHeight).ToString("0.00")
                    + " in by "
                    + Math.Max(measured.PlanWidth, measured.PlanHeight).ToString("0.00")
                    + " in";
            }

            _numbers.Text = "Write  " + _component.DisplayNext().ToString("0") + "     " + size;
        }


        void OnThicknessChanged(object sender, EventArgs e)
        {
            if (_syncingThickness)
                return;
            _component.SetThickness((double)_thicknessBox.Value);
            // Every reading so far was scaled to the old top face.
            _recent.Clear();
            _measuredVersion = -1;
            MeasureFrame();
        }


        // Tape check: the true size typed in beside Measure's reading, logged for the accuracy record.
        void OnCheck(object sender, EventArgs e)
        {
            double measuredWidth;
            double measuredLength;
            int readings;
            if (_measure == null || !CurrentSize(out measuredWidth, out measuredLength, out readings))
            {
                _status.Text = "Measure a board first, then Check it against a tape.";
                return;
            }

            double trueWidth;
            double trueLength;
            if (!AskTrueSize(measuredWidth, measuredLength, out trueWidth, out trueLength))
                return;

            MeasureCheckLog.Check c = new MeasureCheckLog.Check();
            c.MeasuredWidth = measuredWidth;
            c.MeasuredLength = measuredLength;
            c.TrueWidth = Math.Min(trueWidth, trueLength);
            c.TrueLength = Math.Max(trueWidth, trueLength);
            c.Thickness = _component.Thickness;
            c.Exposure = _exposure.Enabled ? _exposure.Value : 0;
            c.Gain = _autoGain;
            c.Brightness = _brightness.Enabled ? _brightness.Value : 0;
            c.CameraHeight = _measure.CameraHeight;
            c.Markers = _measure.MarkerCount;
            c.FittedEdges = _measure.FittedEdges;
            c.SharpenedSides = _measure.SharpenedSides;
            c.LensCorrected = _frameStraight;
            c.Readings = Math.Max(1, readings);
            c.Spread = readings > 1 ? RecentSpread() : 0;
            if (_corners != null)
            {
                PointF centre = new PointF((_corners[0].X + _corners[2].X) / 2, (_corners[0].Y + _corners[2].Y) / 2);
                if (_measure.Mappings != null && _measure.Mappings.Length > 0)
                    centre = MarkerScale.Map(_measure.Mappings[0], centre);
                c.CentreX = centre.X;
                c.CentreY = centre.Y;
                PointF a = _corners[0];
                PointF b = Distance(_corners[0], _corners[1]) >= Distance(_corners[1], _corners[2]) ? _corners[1] : _corners[3];
                c.AngleDegrees = Math.Atan2(b.Y - a.Y, b.X - a.X) * 180 / Math.PI;
            }

            try
            {
                MeasureCheckLog.Append(c);
            }
            catch (Exception ex)
            {
                _status.Text = "Could not save the check. " + ex.Message;
                return;
            }

            SetCameraNote("Check saved: measured " + measuredWidth.ToString("0.000") + " x " + measuredLength.ToString("0.000")
                + ", tape " + c.TrueWidth.ToString("0.000") + " x " + c.TrueLength.ToString("0.000") + ". "
                + MeasureCheckLog.Summary());
        }


        static double Distance(PointF a, PointF b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }


        bool AskTrueSize(double measuredWidth, double measuredLength, out double trueWidth, out double trueLength)
        {
            trueWidth = 0;
            trueLength = 0;
            using (Form dialog = new Form())
            {
                dialog.Text = "Tape check";
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.ClientSize = new Size(360, 150);

                Label info = new Label();
                info.Left = 10;
                info.Top = 10;
                info.Width = 340;
                info.Height = 32;
                info.Text = "Measure read " + measuredWidth.ToString("0.000") + " x " + measuredLength.ToString("0.000")
                    + " in. Type the tape size, e.g. 5 3/8 or 5.375.";

                Label widthLabel = new Label { Left = 10, Top = 50, Width = 60, Text = "Width" };
                TextBox width = new TextBox { Left = 80, Top = 48, Width = 120 };
                Label lengthLabel = new Label { Left = 10, Top = 80, Width = 60, Text = "Length" };
                TextBox length = new TextBox { Left = 80, Top = 78, Width = 120 };
                Button ok = new Button { Text = "Save", Left = 190, Top = 112, Width = 75, DialogResult = DialogResult.OK };
                Button cancel = new Button { Text = "Cancel", Left = 272, Top = 112, Width = 75, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { info, widthLabel, width, lengthLabel, length, ok, cancel });
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;

                while (true)
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return false;
                    if (MeasureCheckLog.TryParseInches(width.Text, out trueWidth)
                        && MeasureCheckLog.TryParseInches(length.Text, out trueLength))
                        return true;
                    info.Text = "Could not read those sizes. Use inches like 5 3/8, 5-3/8 or 5.375.";
                }
            }
        }


        // Lens: first click starts collecting checkerboard views; the calibration solves itself at 20 views,
        // or on a second click once at least 8 are kept.
        void OnLens(object sender, EventArgs e)
        {
            if (!_lensMode)
            {
                if (_camera == null)
                {
                    _status.Text = "Open the camera first.";
                    return;
                }

                _lensMode = true;
                _calibrator = new LensModel.Calibrator();
                _lensButton.Text = "Finish";
                _corners = null;
                _sourceVersion++;
                _measuredVersion = -1;
                SetCameraNote("Lens: hold the printed checkerboard (Shop/LensCheckerboard) flat, fully in frame. Move it "
                    + "over the whole picture, corners too, and tilt it different ways. 0 of " + LensModel.Calibrator.Needed + " views.");
                return;
            }

            if (_calibrator != null && _calibrator.Count >= 8)
            {
                SolveLens();
                return;
            }

            _lensMode = false;
            _calibrator = null;
            _lensButton.Text = "Lens";
            SetCameraNote("Lens calibration cancelled (needs at least 8 views).");
        }


        void SolveLens()
        {
            LensModel.Calibrator calibrator = _calibrator;
            FilterInfo device = _cameras.SelectedItem as FilterInfo;
            _calibrator = null;
            _lensButton.Enabled = false;
            SetCameraNote("Lens: solving from " + calibrator.Count + " views...");
            Task.Run(delegate
            {
                LensModel model = null;
                string error = null;
                try
                {
                    model = calibrator.Solve(out error);
                    if (model != null && device != null)
                        model.Save(device.MonikerString);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                OnUi(delegate
                {
                    _lensMode = false;
                    _lensButton.Text = "Lens";
                    _lensButton.Enabled = true;
                    if (model == null)
                    {
                        SetCameraNote("Lens calibration not saved. " + (error ?? "Try again with more tilted views.")
                            + " Measure keeps working without lens correction.");
                        return;
                    }

                    LensModel old = _lens;
                    _lens = model;
                    if (old != null)
                        old.Dispose();
                    _recent.Clear();
                    _sourceVersion++;
                    _measuredVersion = -1;
                    SetCameraNote("Lens calibrated from " + model.Views + " views, fit " + model.Rms.ToString("0.00")
                        + " px. Frames are now straightened before measuring.");
                });
            });
        }


        void OnAccept(object sender, EventArgs e)
        {
            double a;
            double b;
            int frames;
            if (!CurrentSize(out a, out b, out frames))
            {
                _status.Text = "Nothing to accept yet.";
                return;
            }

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
            _autoPhase = 0;
            _steadyRunning = false;
            _steadyPending = false;
            _lensMode = false;
            _calibrator = null;
            if (_lensButton != null)
            {
                _lensButton.Text = "Lens";
                _lensButton.Enabled = true;
            }

            _locked = false;
            if (_lockButton != null)
                _lockButton.Text = "Lock";

            LensModel lens = _lens;
            _lens = null;
            if (lens != null)
                lens.Dispose();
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
