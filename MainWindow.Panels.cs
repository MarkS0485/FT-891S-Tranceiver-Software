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
    // Function menu, spectrum scope, QRZ log and settings-panel handlers.
    // Split out of MainWindow.xaml.cs (partial class) for readability.
    public partial class MainWindow : MetroWindow
    {
        private void FunctionMenu_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            var code = border.Tag.ToString();
            uint switchValue = uint.Parse(code);

            switch (switchValue)
            {
                case FunctionMenu.Level:
                    break;
                case FunctionMenu.Peak:
                    break;
                case FunctionMenu.Marker:
                    break;
                default:

                    break;
            }

            if (FunctionMenuClass.FunctionMenuSelectedItem > FunctionMenuClass.FunctionModeMaxFunction)
            {
                // if not on a valid adjustable parameter, just default to 1st element in the list which is LEVEL
                FunctionMenuClass.GetBorderByTag(0);
                FunctionModeLabel.Content = FunctionMenuClass.GetName(0);
            }
            else
            {
                FunctionMenuClass.GetBorderByTag(Convert.ToInt16(switchValue));
                FunctionModeLabel.Content = FunctionMenuClass.GetName(Convert.ToByte(switchValue));
            }

            FunctionMenuClass.SetFunctionMenuSelectedItemLevel(0, FunctionValueTextBlock, true);

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("FunctionMenu_MouseLeftButtonDown = ");
                Log.Debug(switchValue);
            }
        }

        private void FunctionMenu_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var border = sender as Border;
            var code = border.Tag.ToString();
            uint switchValue = uint.Parse(code);

            if (FunctionMenuClass.FunctionMenuSelectedItem != Convert.ToByte(switchValue)) return;

            double delta = (e.Delta > 0 ? 1 : -1) * 6.0;

            byte mouseWheelScrollDirection = MenuDirections.NoChange;

            if (delta > 0)
                mouseWheelScrollDirection = MenuDirections.GoUp;
            else if (delta < 0)
                mouseWheelScrollDirection = MenuDirections.GoDown;

            switch (switchValue)
            {
                case FunctionMenu.Level:
                    break;
                case FunctionMenu.Peak:
                    break;
                case FunctionMenu.Marker:
                    break;

                case FunctionMenu.RfPower:
                    if (RigMode == RadioMode.AM || RigMode == RadioMode.AM_N)
                    {
                        if (mouseWheelScrollDirection == MenuDirections.GoUp && FT891S_CatManager.currentRadioState.TXPowerWatts <= (FT891S_CatManager.currentRadioState.TXPowerWattsAMMaximum - FT891S_CatManager.currentRadioState.TXPowerWattsStep))
                            FT891S_CatManager.currentRadioState.TXPowerWatts += FT891S_CatManager.currentRadioState.TXPowerWattsStep;
                        else if (mouseWheelScrollDirection == MenuDirections.GoDown && FT891S_CatManager.currentRadioState.TXPowerWatts >= (FT891S_CatManager.currentRadioState.TXPowerWattsMinimum + FT891S_CatManager.currentRadioState.TXPowerWattsStep))
                            FT891S_CatManager.currentRadioState.TXPowerWatts -= FT891S_CatManager.currentRadioState.TXPowerWattsStep;

                        RfPowerFunctionTextBlock.Text = FT891S_CatManager.currentRadioState.TXPowerWatts.ToString() + "W";

                        _ = _catManager.SendRawAsync("PC" + FT891S_CatManager.currentRadioState.TXPowerWatts.ToString("D3"));
                    }
                    else
                    { 
                        if (mouseWheelScrollDirection == MenuDirections.GoUp && FT891S_CatManager.currentRadioState.TXPowerWatts <= (FT891S_CatManager.currentRadioState.TXPowerWattsMaximum - FT891S_CatManager.currentRadioState.TXPowerWattsStep))
                            FT891S_CatManager.currentRadioState.TXPowerWatts += FT891S_CatManager.currentRadioState.TXPowerWattsStep;
                        else if (mouseWheelScrollDirection == MenuDirections.GoDown && FT891S_CatManager.currentRadioState.TXPowerWatts >= (FT891S_CatManager.currentRadioState.TXPowerWattsMinimum + FT891S_CatManager.currentRadioState.TXPowerWattsStep))
                            FT891S_CatManager.currentRadioState.TXPowerWatts -= FT891S_CatManager.currentRadioState.TXPowerWattsStep;

                        RfPowerFunctionTextBlock.Text = FT891S_CatManager.currentRadioState.TXPowerWatts.ToString() + "W";

                        _ = _catManager.SendRawAsync("PC" + FT891S_CatManager.currentRadioState.TXPowerWatts.ToString("D3"));
                    }
 
                    if (ConsoleDebugLevel == ConsoleDebugLevels.All)
                    {
                        Log.Debug("FunctionMenu_MouseWheel = FunctionMenu.RfPower");
                    }
                    break;

                default:

                    break;
            }
        }

        private void SimulatedWaterfall_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            var code = border.Tag.ToString();
            uint switchValue = uint.Parse(code);

            simulatedWaterfall.ButtonSelection(Convert.ToByte(switchValue));

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("SimulatedWaterfall_MouseLeftButtonDown = ");
                Log.Debug(switchValue);
            }
        }

        private void SpanPopupWindowCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            var code = border.Tag.ToString();
            uint switchValue = uint.Parse(code);

            simulatedWaterfall.ChangeSpanFrequency(Convert.ToByte(switchValue));

            waterFallSweep.ClearBandScope();
            psudo3DWaterfall.ClearWaterfall();

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("SpanPopupWindowCanvas_MouseLeftButtonDown = ");
                Log.Debug(switchValue);
            }
        }

        private void SpeedPopupWindowCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            var code = border.Tag.ToString();
            uint switchValue = uint.Parse(code);

            simulatedWaterfall.ChangeSpeed(Convert.ToByte(switchValue));

            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("SpeedPopupWindowCanvas_MouseLeftButtonDown = ");
                Log.Debug(switchValue);
            }
        }

        private void TimeSliceOnOffCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (waterFallSweep != null)
            {
                // Flip the current state to its opposite value
                waterFallSweep.UseTimeSlicing = !waterFallSweep.UseTimeSlicing;

                // Optional feedback: Update a text block or variable to show the current state
                if (waterFallSweep.UseTimeSlicing)
                {
                    TimeSliceOnOffTextBlock.Text = "ON";
                }
                else
                {
                    TimeSliceOnOffTextBlock.Text = "OFF";
                }
            }
        }

        private void SendOnOffCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_catManager.OutGoingDataLoop_IsRunning)
                _catManager.StopOutgoingDataLoop();
            else
                _catManager.StartOutgoingDataLoop();
        }

        public void SwitchSendRedLEDRectangle(bool state)
        {
            if (state)
                SendRedLEDRectangle.Opacity = 0.5;
            else
                SendRedLEDRectangle.Opacity = 0.2;
        }

        private void ScopeOnOffCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _ = waterFallSweep.ToggleSweepOnOff().ContinueWith(t => YAESU_FT_891_Front_End.Log.Debug(t.Exception?.Message), TaskContinuationOptions.OnlyOnFaulted);
        }

        private async void BandUserControl_BandChanged(object sender, YAESU_FT_891_Front_End.BandChangedEventArgs e)
        {
            // You now have access to both fields right here!
            byte selectedBandCode = e.SelectedBand;
            long targetFrequency = e.SelectedFrequency;

            // Example Usage: Update a MainWindow status bar, radio interface frequency, etc.
            System.Diagnostics.Debug.WriteLine($"Band changed to: {selectedBandCode}, Freq: {targetFrequency} Hz");

            await _catManager.SendCatCommandAsync("BS", new object[] { Convert.ToInt16(selectedBandCode) }, _catManager.OutGoingDataLoopDelay);
        }

        private async void ModeUserControl_ModeChanged(object sender, ModeChangedEventArgs e)
        {
            byte catValue = _modeMapper.ToCAT(e.Mode);

            if (e.Mode == RadioMode.USB)
                await _catManager.SendCatCommandAsync("EX", new object[] { "1107", 0 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.LSB)
                await _catManager.SendCatCommandAsync("EX", new object[] { "1107", 1 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.CW_U)
                await _catManager.SendCatCommandAsync("EX", new object[] { "0707", 0 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.CW_L)
                await _catManager.SendCatCommandAsync("EX", new object[] { "0707", 1 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.DATA_U)
                await _catManager.SendCatCommandAsync("EX", new object[] { "0812", 0 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.DATA_L)
                await _catManager.SendCatCommandAsync("EX", new object[] { "0812", 1 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.RTTY_U)
                await _catManager.SendCatCommandAsync("EX", new object[] { "1011", 0 }, _catManager.OutGoingDataLoopDelay);
            else if (e.Mode == RadioMode.RTTY_L)
                await _catManager.SendCatCommandAsync("EX", new object[] { "1011", 1 }, _catManager.OutGoingDataLoopDelay);

            await _catManager.SendCatCommandAsync("MD", new object[] { 0, ((int)Convert.ToInt16(catValue)).ToString("X") }, _catManager.OutGoingDataLoopDelay);

            await _catManager.SendCatCommandAsync("MD", "0", _catManager.OutGoingDataLoopDelay);
        }

        private void MainRigModeLabelBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {          
            if (modeUserControl.Visibility != Visibility.Visible)
            {
                // 1. Instant Show: Make it visible and reset opacity to full
                modeUserControl.ChangeMode(FT891S_CatManager.currentRadioState.OperatingMode);
                modeUserControl.Visibility = Visibility.Visible;
                modeUserControl.Opacity = 1.0;
            }
            else
            {
                FadeOutUserControl(modeUserControl, 0);
            }
        }

        private void QRZExpandRetractButtonAreaCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (QRZGrid.Visibility == Visibility.Collapsed)
                QRZGrid.Visibility = Visibility;
            else
                QRZGrid.Visibility = Visibility.Collapsed;
        }

        private void QRZSent59Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            QRZSentTextBox.Text = "59";
        }

        private void QRZReceived59Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            QRZReceivedTextBox.Text = "59";
        }

        private async void QRZLogButton_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var qrzService = new QrzLogbookService();

            string myApiKey = "YOUR-QRZ-LOGBOOK-API-KEY"; // Retrieve this from settings

            // Construct a minimal ADIF string. 
            // Format: <fieldname:length>value
            string adifRecord = "<call:5>W1AW<band:3>20m<mode:3>SSB<qso_date:8>20260703<time_on:6>194500<station_callsign:6>ZZ1ZZZ";

            // Disable button to prevent double-clicks
            QRZLogButton.IsEnabled = false;
            QRZLogStatus.Content = "Uploading to QRZ...";

            // async void: a throw from the network call would otherwise reach the dispatcher
            // unhandled (crash) and leave the button permanently disabled. Guard both.
            try
            {
                string result = await qrzService.PushLogEntryAsync(myApiKey, adifRecord);
                QRZLogStatus.Content = result;
            }
            catch (Exception ex)
            {
                QRZLogStatus.Content = $"Upload failed: {ex.Message}";
            }
            finally
            {
                QRZLogButton.IsEnabled = true;
            }

            // Note: A successful response from QRZ looks something like:
            // RESULT=OK&logid=12345678 or an XML structure depending on the key version.
        }

        bool ToggleScreen;
        private void RigExpandRetractButtonAreaCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ToggleScreen == false)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Force it into full grid space
                    Grid.SetRow(MainViewBox, 0);
                    Grid.SetColumn(MainViewBox, 0);
                    Grid.SetRowSpan(MainViewBox, 1);
                    Grid.SetColumnSpan(MainViewBox, 1);

                    // Ensure it is stretchable
                    MainViewBox.HorizontalAlignment = HorizontalAlignment.Stretch;
                    MainViewBox.VerticalAlignment = VerticalAlignment.Stretch;
                    MainViewBox.Stretch = Stretch.Uniform;
                }), System.Windows.Threading.DispatcherPriority.Loaded);

                ToggleScreen = true;
            }
            else
            {
                // Retract to the fixed design size. (The full-screen override that used
                // to follow these lines made retract a no-op — it always stayed full.)
                MainViewBox.Width = 1349;
                MainViewBox.Height = 452;
                MainViewBox.Stretch = Stretch.None;

                ToggleScreen = false;
            }

            Debug.WriteLine(MainViewBox.ActualWidth);
            Debug.WriteLine(MainViewBox.ActualHeight);
        }

        private void MetroWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (!stationSeek.IsScanning)
            {

                if (e.Key == Key.Down)
                {
                    LargeFrequencyDisplay.Frequency -= 1000;

                    e.Handled = true; // Prevent the event from bubbling/scrolling parent containers
                }
                else if (e.Key == Key.Up)
                {
                    LargeFrequencyDisplay.Frequency += 1000;

                    e.Handled = true;
                }

            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            fT891S_SerialPort.LoadComPorts();
        }

        private void ComPortTile_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string selectedPort)
            {
                ComPortNameTextBlock.Text = selectedPort;
                FT891S_CatManager.currentRadioState.ComPort = selectedPort;
                ComPortTextBlock.Text = selectedPort;

                // The user clicked a specific COM port tile
                System.Diagnostics.Debug.WriteLine($"Selected Port: {selectedPort}");

                // TODO: Highlight the active selection visually or initiate connection to the FT-891
            }
        }

        private void SettingsCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (tranceiverDisplayModes.CurrentTransceiverMode.ID != TransceiverModes.Settings)
            {
                TabControlCanvas.Visibility = Visibility.Hidden;
                DefaultCanvas.Visibility = Visibility.Hidden;
                FunctioMenuTabCanvas.Visibility = Visibility.Hidden;
                SettingsTabCanvas.Visibility = Visibility.Visible;

                tranceiverDisplayModes.LastTransceiverMode = tranceiverDisplayModes.CurrentTransceiverMode;

                tranceiverDisplayModes.ToggleTransceiverMode(TransceiverModes.Settings);

                fT891S_SerialPort.LoadComPorts();
            }
            else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.Settings)
            {
                TabControlCanvas.Visibility = Visibility.Visible;
                DefaultCanvas.Visibility = Visibility.Visible;
                FunctioMenuTabCanvas.Visibility = Visibility.Hidden;
                SettingsTabCanvas.Visibility = Visibility.Hidden;

                tranceiverDisplayModes.SwitchToTransceiverMode(tranceiverDisplayModes.LastTransceiverMode.ID);
            }

            // --- WE CLICKED ---
            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("SettingsCanvas_MouseLeftButtonDown");
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Save the current state back to disk
            RadioStateManager.SaveState(FT891S_CatManager.currentRadioState);

            EventHorizonRequesterNotification msg = new EventHorizonRequesterNotification(this, new OracleCustomMessage { MessageTitleTextBlock = "FT891S Information", InformationTextBlock = "You will have to restart FT891S for changes to take affect!" }, RequesterTypes.OK);
            msg.ShowDialog();
        }

        /// <summary>
        /// Live-switch the CAT engine that drives the radio (built-in serial vs the
        /// FT891.Core library). Stops the poll loop, reconnects on the chosen engine,
        /// then resumes — so the change takes effect without restarting the app.
        /// </summary>
        private void CatEngineComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // Ignore the initial population and any no-op reselection.
            if (_catManager == null) return;

            string chosen = CatEngineComboBox.SelectedItem as string;
            if (string.IsNullOrEmpty(chosen) || chosen == CatChannelRegistry.SelectedName) return;

            try
            {
                _catManager.StopOutgoingDataLoop();
                _catManager.Disconnect();

                CatChannelRegistry.SelectedName = chosen;

                _catManager.Connect(FT891S_CatManager.currentRadioState.ComPort);
                _catManager.StartOutgoingDataLoop();

                Log.Debug($"Switched CAT engine to: {chosen}");
            }
            catch (Exception ex)
            {
                Log.Warn($"Failed to switch CAT engine to '{chosen}': {ex.Message}");
            }
        }
    }
}
