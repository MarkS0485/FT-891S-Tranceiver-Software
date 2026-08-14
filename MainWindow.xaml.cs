using CWDecoder;
using Event_Horizon;
using FT891S_CatControl;
using MahApps.Metro.Controls;
using System;
using System.ComponentModel;
using System.Data.Common;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using YAESU_FT_891_Front_End.Models;
using YAESU_FT_891_Front_End.Radio;
using static YAESU_FT_891_Front_End.Animations;
using static YAESU_FT_891_Front_End.HelperFunctions;
using static YAESU_FT_891_Front_End.MyStructs;
using static YAESU_FT_891_Front_End.RigStateChanges;
using static YAESU_FT_891_Front_End.SevenSegmentDisplay;
using static YAESU_FT_891_Front_End.TransceiverDisplayModes;

namespace YAESU_FT_891_Front_End
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : MetroWindow
    {
        double angle = 0;          // current angle
        double radius = 90;        // distance from center

        double centerX;
        double centerY;

        public static bool isDragging = false;

        double tuningStep = 10; // sensitivity (Hz per pixel)

        public FT891S_SerialPort fT891S_SerialPort;

        public FrequencyManagement frequencyManagement;

        public int TransceiverTXRXState = TransceiverStates.RadioTXOff;

        public bool EnableDrag = false;

        public byte ConsoleDebugLevel = ConsoleDebugLevels.CurrentDebug;
        public byte DevelopmentStatus = Development.InProgress;

        public MemorySlot memorySlot;

        public QMBRigStates qMBRigStates;

        public StationSeek stationSeek;

        private CWDecoderEngine decoder;
        public SimulatedWaterfall simulatedWaterfall;

        public Sprite sprite;
        public WaterFallSweep waterFallSweep;

        // The UI depends on the CAT abstraction, not a concrete engine. The transport
        // engine underneath is chosen via CatChannelRegistry (see Init_Startup).
        public ICatBackend _catManager;

        public PacketManagement packetManagement;

        public CATCommandLog cATCommandLog;

        public TransceiverDisplayModes tranceiverDisplayModes;

        public static IModeMapper _modeMapper;

        public Pseudo3DWaterfall psudo3DWaterfall;

        public FilterWave filterWave;

        // Cached so the value-changed subscriptions can be removed on close
        // (DependencyPropertyDescriptor.AddValueChanged roots the target otherwise).
        private DependencyPropertyDescriptor _freqDescriptor;
        private DependencyPropertyDescriptor _editDescriptor;

        public MainWindow()
        {
            InitializeComponent();

            EnableDrag = true;
            this.AllowsTransparency = true;

            // 1. Listen for when the user changes the frequency via the UI digits
            _freqDescriptor = DependencyPropertyDescriptor.FromProperty(
                FrequencyDisplay.FrequencyProperty, typeof(FrequencyDisplay));

            _freqDescriptor.AddValueChanged(LargeFrequencyDisplay, OnFrequencyUiChanged);

            // 2. Listen for when the user starts/stops spinning the wheel
            _editDescriptor = DependencyPropertyDescriptor.FromProperty(
                FrequencyDisplay.IsDigitEditingProperty, typeof(FrequencyDisplay));

            _editDescriptor.AddValueChanged(LargeFrequencyDisplay, OnUiEditStateChanged);
        }

        private async void OnFrequencyUiChanged(object sender, EventArgs e)
        {
            // These value-changed events can fire before Init_Startup creates the manager.
            if (_catManager == null) return;

            // This runs instantly when the user finishes scrolling a digit!
            long newFrequency = LargeFrequencyDisplay.Frequency;

            FT891S_CatManager.currentRadioState.VfoAFrequency = newFrequency;
            try
            {
                await _catManager.SendCatCommandAsync("FA", new object[] { newFrequency }, 5);
            }
            catch (Exception ex)
            {
                Log.Warn($"Send frequency failed: {ex.Message}");
            }

            Log.Debug($"Sending new frequency to radio: {newFrequency} Hz");
        }

        private void OnUiEditStateChanged(object sender, EventArgs e)
        {
            if (_catManager == null) return;

            if (LargeFrequencyDisplay.IsDigitEditing)
            {
                // User is spinning the wheel! Stop your continuous polling timer here
                //StopRadioPollingTimer();
                _catManager.StopOutgoingDataLoop();
            }
            else
            {
                // User walked away / closed edit. Resume fetching live data from the rig
                //StartRadioPollingTimer();
                _catManager.StartOutgoingDataLoop();
            }
        }
        private bool _started;
        void Init_Startup()
        {
            // Loaded can fire more than once (re-entering the visual tree). Startup creates
            // timers, subscribes events and opens the port exactly once.
            if (_started) return;
            _started = true;

            fT891S_SerialPort = new FT891S_SerialPort(this);

            memorySlot = new MemorySlot(this);

            qMBRigStates = new QMBRigStates(this);

            stationSeek = new StationSeek(this);

            frequencyManagement = new FrequencyManagement(this);

            centerX = Canvas.GetLeft(FingerIndentImage);
            centerY = Canvas.GetTop(FingerIndentImage);

            FastNormalBorder.Visibility = Visibility.Hidden;

            _blurTimer = new DispatcherTimer();
            _blurTimer.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            _blurTimer.Tick += BlurTimer_Tick;
            _blurTimer.Start();

            _blurTimer2 = new DispatcherTimer();
            _blurTimer2.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            _blurTimer2.Tick += BlurTimer2_Tick;
            _blurTimer2.Start();

            _blurTimer3 = new DispatcherTimer();
            _blurTimer3.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            _blurTimer3.Tick += BlurTimer3_Tick;
            _blurTimer3.Start();

            _blurTimer4 = new DispatcherTimer();
            _blurTimer4.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
            _blurTimer4.Tick += BlurTimer4_Tick;
            _blurTimer4.Start();

            FunctionMenuClass functionMenu = new FunctionMenuClass(this, FunctionMenuGrid, FunctionModeLabel);

            FT891S_CatManager.currentRadioState.TXPowerWatts = 5; //default rf power 5 watts for safety
            RfPowerFunctionTextBlock.Text = FT891S_CatManager.currentRadioState.TXPowerWatts.ToString() + "W";

            decoder = new CWDecoderEngine();

            decoder.TextDecoded += Decoder_TextDecoded;
            decoder.SignalPowerUpdated += Decoder_SignalPowerUpdated;

            simulatedWaterfall = new SimulatedWaterfall(this, frequencyManagement);

            packetManagement = new PacketManagement(this);

            cATCommandLog = new CATCommandLog(this);

            // Load the saved state or defaults
            FT891S_CatManager.currentRadioState = RadioStateManager.LoadState();
            // Apply values to your UI elements / radio binding here
            //FT891S_CatManager.currentRadioState.ComPort = "COM8";

            sprite = new Sprite(this, WaterfallCanvas, BandScopeCanvas);

            waterFallSweep = new WaterFallSweep(this, BandScopeCanvas, SweepYellowCursorCanvas);

            _catManager = new FT891S_CatManager(this, this.Dispatcher);

            // Open the CAT transport chosen in the engine selector (built-in serial by
            // default). Done after the manager exists so incoming data has a target.
            _catManager.Connect(FT891S_CatManager.currentRadioState.ComPort);

            // Populate the CAT engine selector with the registered transports.
            foreach (var engine in CatChannelRegistry.Available)
                CatEngineComboBox.Items.Add(engine.Name);
            CatEngineComboBox.SelectedItem = CatChannelRegistry.SelectedName;

            bandUserControl.Visibility = Visibility.Hidden;
            modeUserControl.Visibility = Visibility.Hidden;

            tranceiverDisplayModes = new TransceiverDisplayModes(this);

            tranceiverDisplayModes.SwitchToTransceiverMode(TransceiverModes.BootUp);

            _modeMapper = new FT891ModeMapper();
            modeUserControl.SetSupportedModes(_modeMapper.SupportedModes);

            _catManager.StartOutgoingDataLoop();

            //ApplyKnobInput3(0);
            //ApplyKnobInput4(0);

            // 1. Initialize your new class (Targeting 800x600 canvas)
            psudo3DWaterfall = new Pseudo3DWaterfall(this, WaterfallImage);

            // 2. Assign the generated bitmap to the XAML Image control
            WaterfallImage.Source = psudo3DWaterfall.Bitmap;

            filterWave = new FilterWave(this, MyFilterWave);

            //filterWave.UpdateFromRadio("NB", object value)
        }

        private void BlurTimer_Tick(object sender, EventArgs e)
        {
            HandleBlurTimerTick(ref _lastBlurSpeed, ref _blurImpulse, ref _lastMoveTime, RigBlurVFOCanvasBlurEffect, RigBlurVFOCanvas, _blurTimer);
        }
        private void BlurTimer2_Tick(object sender, EventArgs e)
        {
            HandleBlurTimerTick(ref _lastBlurSpeed2, ref _blurImpulse2, ref _lastMoveTime2, SelectionKnobCanvasBlurEffect, SelectionKnobBrurCanvas, _blurTimer2);
        }
        private void BlurTimer3_Tick(object sender, EventArgs e)
        {
            HandleBlurTimerTick(ref _lastBlurSpeed3, ref _blurImpulse3, ref _lastMoveTime3, RFGainKnobCanvasBlurEffect, RFGainKnobBrurCanvas, _blurTimer3);
        }
        private void BlurTimer4_Tick(object sender, EventArgs e)
        {
            HandleBlurTimerTick(ref _lastBlurSpeed4, ref _blurImpulse4, ref _lastMoveTime4, AFGainKnobCanvasBlurEffect, AFGainKnobBrurCanvas, _blurTimer4);
        }

        private void Decoder_TextDecoded(object sender, string text)
        {
            // If you don't do this, WPF will intermittently lock up or crash
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                CWDecoderTextBlock.Text += text;
            }));
        }

        private void Decoder_SignalPowerUpdated(object sender, double power)
        {
            // If you don't do this, WPF will intermittently lock up or crash
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                CWDecoderPowerTextBlock.Text = $"Power: {power:F5}";
            }));
        }

        private void MetroWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Persist first so a fault during cleanup can never lose the saved settings.
            try { RadioStateManager.SaveState(FT891S_CatManager.currentRadioState); }
            catch (Exception ex) { Log.Warn($"Save on close failed: {ex.Message}"); }

            if (decoder != null)
            {
                decoder.Stop();
                decoder.Dispose();
            }

            // Stop polling and release the transport (COM/TCP) so the port is free on relaunch.
            _catManager?.StopOutgoingDataLoop();
            _catManager?.Disconnect();

            // Stop the blur timers so their ticks don't fire against a closing window.
            StopBlurTimer(_blurTimer, BlurTimer_Tick);
            StopBlurTimer(_blurTimer2, BlurTimer2_Tick);
            StopBlurTimer(_blurTimer3, BlurTimer3_Tick);
            StopBlurTimer(_blurTimer4, BlurTimer4_Tick);

            // Remove the DependencyPropertyDescriptor subscriptions (else they root the window).
            _freqDescriptor?.RemoveValueChanged(LargeFrequencyDisplay, OnFrequencyUiChanged);
            _editDescriptor?.RemoveValueChanged(LargeFrequencyDisplay, OnUiEditStateChanged);
        }

        private static void StopBlurTimer(DispatcherTimer timer, EventHandler tick)
        {
            if (timer == null) return;
            timer.Stop();
            timer.Tick -= tick;
        }
        
        private void MetroWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Init_Startup();
        }

        public void UpdateMeter(Rectangle rectangle, int catValue)
        {
            catValue = Math.Max(0, Math.Min(195, catValue));
            rectangle.Width = (catValue / 195.0) * 140.0;

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("width = ");
                Log.Debug(rectangle.Width);
            }
        }

        public void SpinDial(byte direction)
        {
            switch (direction)
            {
                case MyStructs.DialDirection.None:
                    break;

                case MyStructs.DialDirection.Clockwise:
                    angle += 0.05; // adjust speed
                    break;

                case MyStructs.DialDirection.AntiClockwise:
                    angle -= 0.05;
                    break;
            }

            // convert angle → position
            double x = centerX + radius * Math.Cos(angle);
            double y = centerY + radius * Math.Sin(angle);

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug($"X={x} Y={y} angle={angle}");
            }

            Canvas.SetLeft(FingerIndentImage, x - FingerIndentImage.ActualWidth / 2);
            Canvas.SetTop(FingerIndentImage, y - FingerIndentImage.ActualHeight / 2);
        }
       
        public static int GetSMeterInteger(int rawValue)
        {
            // Guard against stray/negative CAT values (mirrors GetSMeterIntegerForBandScope).
            rawValue = Math.Max(0, rawValue);

            // Range 0 to 105 maps to S0 through S9
            if (rawValue <= 105)
            {
                // Dividng by 11.6 to spread 105 units across 9 S-levels
                return (int)Math.Round(rawValue / 11.6);
            }

            // Range 106 to 195 maps to 10dB through 60dB over
            // We subtract 105 to get the "overage", then scale it to a max of 60
            else
            {
                int dbOver = (int)Math.Round((rawValue - 105) / 1.5);

                // Clamp to 60 to prevent overflow from stray CAT bytes
                return Math.Min(60, dbOver);
            }
        }
        public static int GetSMeterIntegerForBandScope(int rawValue)
        {
            int baseValue;

            // 1. Range 0 to 105 maps to S0 through S9
            if (rawValue <= 105)
            {
                // Ensure we don't drop below 0 for unexpected negative raw values
                int clampedRaw = Math.Max(0, rawValue);
                baseValue = (int)Math.Round(clampedRaw / 11.6);
            }
            // 2. Range 106 to 195 maps to 10dB through 60dB over
            else
            {
                int dbOver = (int)Math.Round((rawValue - 105) / 1.5);
                // Clamp to 60 to prevent overflow from stray CAT bytes
                baseValue = Math.Min(60, dbOver);
            }

            // 3. Scale the final result across 50 (Original Max was 60)
            // Multiplying by 50.0 / 60.0 ensures accurate floating-point math before rounding
            return (int)Math.Round(baseValue * (50.0 / 60.0));
        }

        public void UpdateTransceiverTXRXState(int state)
        {
            if (state == TransceiverStates.RadioTXOn)
            {
                DefaultMeterLabel.Content = "COMP";
                TransceiverTXRXState = TransceiverStates.RadioTXOn;
                
                TXMetersCanvas.Visibility = Visibility.Visible;

                BarGraphSignalMetersCanvas.Visibility = Visibility.Visible;
                AnalogueSignalMeterViewbox.Visibility = Visibility.Hidden;

                SetRigLEDColor(this, RigLEDColors.Red);
            }
            else if (state == TransceiverStates.RadioTXOff && RigMode != RadioMode.FM)
            {
                DefaultMeterLabel.Content = "S";
                TransceiverTXRXState = TransceiverStates.RadioTXOff;
                
                TXMetersCanvas.Visibility = Visibility.Hidden;

                BarGraphSignalMetersCanvas.Visibility =  Visibility.Hidden;
                AnalogueSignalMeterViewbox.Visibility = Visibility.Visible;


                SetRigLEDColor(this, RigLEDColors.LightGray);
            }
            else if (state == TransceiverStates.RadioTXOff && RigMode == RadioMode.FM)
            {
                DefaultMeterLabel.Content = "S";
                TransceiverTXRXState = TransceiverStates.RadioTXOff;
                
                TXMetersCanvas.Visibility = Visibility.Hidden;

                BarGraphSignalMetersCanvas.Visibility = Visibility.Hidden;
                AnalogueSignalMeterViewbox.Visibility = Visibility.Visible;
            }
        }

        public void AddFoundStationToListView(StationSeekClass station)
        {
            StationScopeListView.Items.Add(new StationScope(this, station, frequencyManagement));
        }

        // --- State Fields ---
        private Point _lastMousePos;
        private double _lastBlurSpeed = 0;
        private double _blurImpulse = 0;
        private DateTime _lastMoveTime = DateTime.Now;
        private DispatcherTimer _blurTimer;

        private Point _lastMousePos2;
        private double _lastBlurSpeed2 = 0;
        private double _blurImpulse2 = 0;
        private DateTime _lastMoveTime2 = DateTime.Now;
        private DispatcherTimer _blurTimer2;

        private Point _lastMousePos3;
        private double _lastBlurSpeed3 = 0;
        private double _blurImpulse3 = 0;
        private DateTime _lastMoveTime3 = DateTime.Now;
        private DispatcherTimer _blurTimer3;

        private Point _lastMousePos4;
        private double _lastBlurSpeed4 = 0;
        private double _blurImpulse4 = 0;
        private DateTime _lastMoveTime4 = DateTime.Now;
        private DispatcherTimer _blurTimer4;

        // --- Frequency Constraints ---
        private const long MinFrequency = 1000;
        private const long MaxFrequency = 60000000;

    }
}