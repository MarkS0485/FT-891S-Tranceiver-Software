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
    // Dial, gain-knob and front-panel button input handlers.
    // Split out of MainWindow.xaml.cs (partial class) for readability.
    public partial class MainWindow : MetroWindow
    {
        // (Previously took a DateTime lastMoveTime by value and assigned to it — a no-op.
        //  The caller's timestamp is updated by ProcessKnobRotation, so it's dropped here.)
        private void SignifyMovement(Canvas blurCanvas, DispatcherTimer blurTimer)
        {
            blurCanvas.Visibility = Visibility.Visible;

            if (blurTimer != null && !blurTimer.IsEnabled)
            {
                blurTimer.Start();
            }
        }

        private void ApplyKnobInput(double deltaY)
        {
            DateTime now = DateTime.Now;

            double dt = (now - _lastMoveTime).TotalMilliseconds;
            if (dt <= 0) dt = 1;

            double speed = Math.Abs(deltaY) / dt;
            _lastBlurSpeed = (_lastBlurSpeed * 0.8) + (speed * 0.2);

            FT891S_CatManager.currentRadioState.VfoAFrequency += (long)(deltaY * tuningStep);

            // FIXED: Traditional clamping math for backwards compatibility (.NET Framework)
            if (FT891S_CatManager.currentRadioState.VfoAFrequency < MinFrequency) FT891S_CatManager.currentRadioState.VfoAFrequency = MinFrequency;
            if (FT891S_CatManager.currentRadioState.VfoAFrequency > MaxFrequency) FT891S_CatManager.currentRadioState.VfoAFrequency = MaxFrequency;

            frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, FT891S_CatManager.currentRadioState.VfoAFrequency, MainFrequencyTextBlock);

            _lastMoveTime = now;
        }

        private void ApplyKnobInput2(double deltaY)
        {
            DateTime now = DateTime.Now;

            double dt = (now - _lastMoveTime2).TotalMilliseconds;
            if (dt <= 0) dt = 1;

            double speed = Math.Abs(deltaY) / dt;
            _lastBlurSpeed2 = (_lastBlurSpeed2 * 0.8) + (speed * 0.2);

            if (deltaY > 0 && QMBListView.SelectedIndex > 0)
            {
                QMBListView.SelectedIndex--;
            }
            else if (deltaY < 0 && QMBListView.SelectedIndex < QMBListView.Items.Count - 1)
            {
                QMBListView.SelectedIndex++;
            }

            /*StationScope item = (StationScope)QMBListView.Items[QMBListView.SelectedIndex];

            UpdateFrequency(item.station.Frequency);

            SetFrequency(item.station.Frequency);

            SetRfGain(_port, 20);*/

            _lastMoveTime2 = now;
        }

        private async void ApplyKnobInput3(double deltaY)
        {
            DateTime now = DateTime.Now;

            double dt = (now - _lastMoveTime3).TotalMilliseconds;
            if (dt <= 0) dt = 1;

            double speed = Math.Abs(deltaY) / dt;
            _lastBlurSpeed3 = (_lastBlurSpeed3 * 0.8) + (speed * 0.2);

            // RF gain steps by 1 within 0..30.
            int step = (deltaY > 0) ? 1 : -1;
            if (deltaY == 0) step = 0;

            int proposedValue = FT891S_CatManager.currentRadioState.RFGain + step;
            FT891S_CatManager.currentRadioState.RFGain = Math.Min(Math.Max(proposedValue, 0), 30);

            UpdateKnobInput3(); // shared foreground + text update

            try
            {
                await _catManager.SendCatCommandAsync("RG", new object[] { 0, FT891S_CatManager.currentRadioState.RFGain }, _catManager.OutGoingDataLoopDelay);
            }
            catch (Exception ex) { Log.Warn($"RF gain send failed: {ex.Message}"); }

            _lastMoveTime3 = now;
        }

        public void UpdateKnobInput3()
        {
            RFGainTextBlock.Foreground = FT891S_CatManager.currentRadioState.RFGain == 0 ? Brushes.Red : Brushes.White;
            RFGainTextBlock.Text = FT891S_CatManager.currentRadioState.RFGain.ToString() + " RF";
        }

        private async void ApplyKnobInput4(double deltaY)
        {
            DateTime now = DateTime.Now;

            double dt = (now - _lastMoveTime4).TotalMilliseconds;
            if (dt <= 0) dt = 1;

            double speed = Math.Abs(deltaY) / dt;
            _lastBlurSpeed4 = (_lastBlurSpeed4 * 0.8) + (speed * 0.2);

            // AF gain steps by 10 within 0..255.
            int step = (deltaY > 0) ? 10 : -10;
            if (deltaY == 0) step = 0;

            int proposedValue = FT891S_CatManager.currentRadioState.AFGain + step;
            FT891S_CatManager.currentRadioState.AFGain = Math.Min(Math.Max(proposedValue, 0), 255);

            UpdateKnobInput4(); // shared foreground + text update

            try
            {
                await _catManager.SendCatCommandAsync("AG", new object[] { 0, FT891S_CatManager.currentRadioState.AFGain }, _catManager.OutGoingDataLoopDelay);
            }
            catch (Exception ex) { Log.Warn($"AF gain send failed: {ex.Message}"); }

            _lastMoveTime4 = now;
        }

        public void UpdateKnobInput4()
        {
            AFGainTextBlock.Foreground = FT891S_CatManager.currentRadioState.AFGain == 0 ? Brushes.Red : Brushes.White;
            AFGainTextBlock.Text = FT891S_CatManager.currentRadioState.AFGain.ToString() + " AF";
        }

        private void VFOKnobAreaCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            isDragging = true;

            _lastMousePos = e.GetPosition(VFOKnobAreaCanvas);
            VFOKnobAreaCanvas.CaptureMouse();

            RigBlurVFOCanvas.Visibility = Visibility.Visible;
            _lastBlurSpeed = 0;
            _lastMoveTime = DateTime.Now;

            RigBlurVFOCanvasBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            RigBlurVFOCanvasBlurEffect.Radius = 0;
        }

        private void VFOKnobAreaCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging) return;
            e.Handled = true;

            Point pos = e.GetPosition(VFOKnobAreaCanvas);
            double deltaY = _lastMousePos.Y - pos.Y;

            // (No drag/click gate here — the VFO knob has no click-toggle. The old guard
            //  compared against a timestamp field that was never set, so it was always true.)
            ApplyKnobInput(deltaY);
            ProcessKnobRotation(ref _lastBlurSpeed, ref _blurImpulse, ref _lastMoveTime, RigBlurVFOCanvas, deltaY);
            SignifyMovement(RigBlurVFOCanvas, _blurTimer);

            _lastMousePos = pos;
        }

        private void VFOKnobAreaCanvas_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            isDragging = false;
            VFOKnobAreaCanvas.ReleaseMouseCapture();

            // Kill tracking properties instantly so decay steps drop cleanly straight to 0
            _lastBlurSpeed = 0;
            _blurImpulse = 0;

            if (_blurTimer != null && !_blurTimer.IsEnabled)
            {
                _blurTimer.Start();
            }
        }

        private void VFOKnobAreaCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            if (!isDragging) _lastBlurSpeed = 0;

            double delta = (e.Delta > 0 ? 1 : -1) * 6.0;
            ApplyKnobInput(delta);

            // Accumulate structural wheel impulse capped tightly at 6
            _blurImpulse += Math.Abs(delta) * 0.8;
            if (_blurImpulse > 6.0) _blurImpulse = 6.0;

            SignifyMovement(RigBlurVFOCanvas, _blurTimer);
        }

        private void RigCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (EnableDrag && Mouse.LeftButton == MouseButtonState.Pressed)
                this.DragMove();
        }

        private void StartStationSeekButton_Click(object sender, RoutedEventArgs e)
        {
            FoundStationCountGrid.Visibility = System.Windows.Visibility.Visible;
            FoundStationCountLabel.Content = 0;

            _ = stationSeek.SeekActiveStations(this, 14100000, 14380000, 500, 3, FoundStationCountLabel);
        }

        private void FButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                tranceiverDisplayModes.ToggleTransceiverMode(tranceiverDisplayModes.CurrentTransceiverMode.ID);
            });
        }

        private void AButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (stationSeek.IsScanning == true) stationSeek.RequestToStopScanning = true;

                FoundStationCountGrid.Visibility = System.Windows.Visibility.Visible;
                FoundStationCountLabel.Content = 0;

                _ = stationSeek.SeekActiveStations(this, 3500000, 3700000, 500, Convert.ToInt16(StationScopeSignalStrengthThresholdNumericUpDown.Value), FoundStationCountLabel);
            }); 
        }

        private void BButtonCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (stationSeek.IsScanning == true) stationSeek.RequestToStopScanning = true;

                FoundStationCountGrid.Visibility = System.Windows.Visibility.Visible;
                FoundStationCountLabel.Content = 0;

                _ = stationSeek.SeekActiveStations(this, 7100000, 7200000, 500, Convert.ToInt16(StationScopeSignalStrengthThresholdNumericUpDown.Value), FoundStationCountLabel);
            });
        }

        private void CButtonCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (stationSeek.IsScanning == true) stationSeek.RequestToStopScanning = true;

                FoundStationCountGrid.Visibility = System.Windows.Visibility.Visible;
                FoundStationCountLabel.Content = 0;

                _ = stationSeek.SeekActiveStations(this, 14100000, 14380000, 500, Convert.ToInt16(StationScopeSignalStrengthThresholdNumericUpDown.Value), FoundStationCountLabel);
            });
        }

        private async void FastButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, async () =>
            {
                if (tuningStep == 10)
                {
                    tuningStep = 100;
                    FastNormalBorder.Visibility = Visibility.Visible;
                    await _catManager.SendCatCommandAsync("FS", new object[] { (int)FastStep.FastStep_ON }, _catManager.OutGoingDataLoopDelay);
                }
                else
                {
                    tuningStep = 10;
                    FastNormalBorder.Visibility = Visibility.Hidden;
                    await _catManager.SendCatCommandAsync("FS", new object[] { (int)FastStep.FastStep_OFF }, _catManager.OutGoingDataLoopDelay);
                }
            });
        }

        private void PowerOffButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                _catManager.StopOutgoingDataLoop();
                Application.Current.Shutdown();
            });
        }

        public int stationScopeListViewSelectedItem;

        private async void StationScopeListView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DependencyObject dep = (DependencyObject)e.OriginalSource;

            while ((dep != null) && !(dep is StationScope))
            {
                dep = VisualTreeHelper.GetParent(dep);
            }

            if (dep == null)
                return;

            StationScope item = (StationScope)dep;

            StationScopeListView.SelectedItem = item;

            stationScopeListViewSelectedItem = StationScopeListView.SelectedIndex;

            stationSeek.UpdateFoundStationCountLabel(FoundStationCountLabel, stationSeek.StationSeekActiveList[StationScopeListView.SelectedIndex].ID.ToString() + " of " + stationSeek.StationSeekActiveList.Count);

            frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, item.station.Frequency, MainFrequencyTextBlock);

            //yAESU_FT_891_CAT_Dictionary.SetRfGain(fT891S_SerialPort._port, 20);
            await _catManager.SendCatCommandAsync("RG", new object[] { 0, 30 }, _catManager.OutGoingDataLoopDelay);
        }
        private async void QMBListView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DependencyObject dep = (DependencyObject)e.OriginalSource;

            while ((dep != null) && !(dep is StationScope))
            {
                dep = VisualTreeHelper.GetParent(dep);
            }

            if (dep == null)
                return;

            StationScope item = (StationScope)dep;

            QMBListView.SelectedItem = item;

            stationScopeListViewSelectedItem = QMBListView.SelectedIndex;

            //add ability to send these freq's to rig QMB

            frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, item.station.Frequency, MainFrequencyTextBlock);

            //yAESU_FT_891_CAT_Dictionary.SetRfGain(fT891S_SerialPort._port, 20);
            await _catManager.SendCatCommandAsync("RG", new object[] { 0, 30 }, _catManager.OutGoingDataLoopDelay);

            if (ConsoleDebugLevel == ConsoleDebugLevels.CurrentDebug)
            {
                Log.Debug("QMBListView_PreviewMouseLeftButtonDown");
                Log.Debug("stationScopeListViewSelectedItem = ");
                Log.Debug(stationScopeListViewSelectedItem);
            }
        }

        private void CLARButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (decoder.IsRunning)
                {
                    decoder.Stop();
                }
                else
                {
                    CWDecoderTextBlock.Text = string.Empty;
                    decoder.Start();
                }
            });
        }

        private void StationScopeSignalStrengthThresholdNumericUpDown_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            var value = StationScopeSignalStrengthThresholdNumericUpDown.Value;
            if (ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug(value);
            }
        }

        private void OMBButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (StationScopeListView.SelectedIndex != -1)
                {
                    RadioState radioState = new RadioState { VfoAFrequency = stationSeek.StationSeekActiveList[stationScopeListViewSelectedItem].Frequency, SMeter = stationSeek.StationSeekActiveList[stationScopeListViewSelectedItem].SignalStrength };

                    qMBRigStates.AddNewRigStateToList(QMBListView, radioState);
                }

                if (ConsoleDebugLevel == ConsoleDebugLevels.All)
                {
                    Log.Debug("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF");
                    Log.Debug("QMBRigStatesList.Count = ");
                    Log.Debug(qMBRigStates.QMBRigStatesList.Count);
                    Log.Debug("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF");
                }

                qMBRigStates.ListRigStates();
            });
        }

        private void MVButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, async () =>
            {
                // Properly await the single sweep execution path
                await waterFallSweep.ToggleSweepOnOff(forceSingleSweep: true);
            });
        }

        int ScanningState = 0;
        private async void VMButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                
            });

            if (ScanningState == 0)
            {
                waterFallSweep.SweepActive = true;
                ScanningState = 1;
                await _catManager.SendCatCommandAsync("SC", new object[] { ScanningState }, _catManager.OutGoingDataLoopDelay);
            }
            else if (ScanningState == 1)
            {
                waterFallSweep.SweepActive = true;
                ScanningState = 2;
                await _catManager.SendCatCommandAsync("SC", new object[] { ScanningState }, _catManager.OutGoingDataLoopDelay);
            }
            else if (ScanningState == 2)
            {
                waterFallSweep.SweepActive = false;
                ScanningState = 0;
                await _catManager.SendCatCommandAsync("SC", new object[] { ScanningState }, _catManager.OutGoingDataLoopDelay);
            }
        }

        private void VMToggleButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {

            });
        }

        private void ABButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                memorySlot.SwapVFOs(this);
            });
        }

        private void BandButtonCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Canvas c = (Canvas)sender;
            AnimateButtonClick(c, () =>
            {
                if (bandUserControl.Visibility != Visibility.Visible)
                {
                    // 1. Instant Show: Make it visible and reset opacity to full
                    bandUserControl.Visibility = Visibility.Visible;
                    bandUserControl.Opacity = 1.0;
                }
                else
                {
                    FadeOutUserControl(bandUserControl, 0);
                }
            });
        }

        private void RFGainKnobAreaCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            if (!isDragging)
                _lastBlurSpeed3 = 0;

            double delta = (e.Delta > 0 ? 1 : -1) * 6.0;
            ApplyKnobInput3(delta);

            if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.FunctionMenu)
            {
                if (delta > 0)
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoRight);
                else
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoLeft);
            }
            else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.MainWaterfall)
            {
                simulatedWaterfall.DoScrollBasedOnCursorMode(delta);
            }

            _blurImpulse3 += Math.Abs(delta) * 0.8;
            if (_blurImpulse3 > 6.0)
                _blurImpulse3 = 6.0;

            SignifyMovement(RFGainKnobBrurCanvas, _blurTimer3);
        }

        DateTime RFGainKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.MinValue;

        private void RFGainKnobAreaCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            RFGainKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.Now;

            e.Handled = true;
            isDragging = true;

            _lastMousePos3 = e.GetPosition(RFGainKnobAreaCanvas);
            RFGainKnobAreaCanvas.CaptureMouse();

            RFGainKnobBrurCanvas.Visibility = Visibility.Visible;
            _lastBlurSpeed3 = 0;
            _lastMoveTime3 = DateTime.Now;

            RFGainKnobCanvasBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            RFGainKnobCanvasBlurEffect.Radius = 0;
        }

        // 1. Add this field at the top of your class to track the last update time
        private DateTime _lastKnobUpdateTime3 = DateTime.MinValue;
        private void RFGainKnobAreaCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging) return;
            e.Handled = true;

            // --- TIME THROTTLE START ---
            // Only allow changes every 50 milliseconds (adjust this to change speed)
            if ((DateTime.Now - _lastKnobUpdateTime3).TotalMilliseconds < 50)
            {
                return; // Too soon! Ignore this mouse twitch.
            }
            // --- TIME THROTTLE END ---

            Point pos = e.GetPosition(RFGainKnobAreaCanvas);
            double deltaY = _lastMousePos3.Y - pos.Y;

            if (DateTime.Now > (RFGainKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                // Now we can use a very simple modifier because the events are spaced out
                double controlledDelta = deltaY * 0.5;

                ApplyKnobInput3(controlledDelta);

                // Update the timestamp *only* when a valid movement happens
                _lastKnobUpdateTime3 = DateTime.Now;
            }

            ProcessKnobRotation(ref _lastBlurSpeed3, ref _blurImpulse3, ref _lastMoveTime3, RFGainKnobBrurCanvas, deltaY);
            SignifyMovement(RFGainKnobBrurCanvas, _blurTimer3);

            _lastMousePos3 = pos;
        }
        public int lastRFGain = 100;
        private async void RFGainKnobAreaCanvas_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            // CRITICAL FIX: These MUST happen every time the mouse is released, 
            // otherwise a fast click leaves the canvas permanently dragging!
            e.Handled = true;
            isDragging = false;
            RFGainKnobAreaCanvas.ReleaseMouseCapture();

            // Check if it was a genuine long press/drag or just a quick click
            if (DateTime.Now > (RFGainKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                // --- WE WERE DRAGGING ---
                // Kill tracking properties instantly so decay steps drop cleanly straight to 0
                _lastBlurSpeed3 = 0;
                _blurImpulse3 = 0;

                if (_blurTimer3 != null && !_blurTimer3.IsEnabled)
                {
                    _blurTimer3.Start();
                }
            }
            else
            {
                // RFGain is clamped to 0..30, so the old "< 255" upper bound was dead.
                if (FT891S_CatManager.currentRadioState.RFGain > 0)
                {
                    lastRFGain = FT891S_CatManager.currentRadioState.RFGain;

                    FT891S_CatManager.currentRadioState.RFGain = 0;
                    RFGainTextBlock.Foreground = Brushes.Red;
                    await _catManager.SendCatCommandAsync("RG", new object[] { 0, 0 }, _catManager.OutGoingDataLoopDelay);
                }
                else
                {
                    FT891S_CatManager.currentRadioState.RFGain = lastRFGain;
                    RFGainTextBlock.Foreground = new SolidColorBrush(Colors.White);
                    await _catManager.SendCatCommandAsync("RG", new object[] { 0, lastRFGain }, _catManager.OutGoingDataLoopDelay);
                }

                // --- WE CLICKED ---
                if (ConsoleDebugLevel == ConsoleDebugLevels.CurrentDebug)
                {
                    Log.Debug("RFGainKnobAreaCanvas_MouseLeftButtonDown (Triggered via fast-click threshold) = " + lastRFGain);
                    Log.Debug(FT891S_CatManager.currentRadioState.RFGain);
                }

                // Hide the blur canvas since we didn't actually spin the knob
                RFGainKnobBrurCanvas.Visibility = Visibility.Collapsed;
            }
        }

        private void AFGainKnobAreaCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            if (!isDragging)
                _lastBlurSpeed4 = 0;

            double delta = (e.Delta > 0 ? 1 : -1) * 6.0;
            ApplyKnobInput4(delta);

            if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.FunctionMenu)
            {
                if (delta > 0)
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoRight);
                else
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoLeft);
            }
            else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.MainWaterfall)
            {
                simulatedWaterfall.DoScrollBasedOnCursorMode(delta);
            }

            _blurImpulse4 += Math.Abs(delta) * 0.8;
            if (_blurImpulse4 > 6.0)
                _blurImpulse4 = 6.0;

            SignifyMovement(AFGainKnobBrurCanvas, _blurTimer4);
        }

        DateTime AFGainKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.MinValue;

        private void AFGainKnobAreaCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            AFGainKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.Now;

            e.Handled = true;
            isDragging = true;

            _lastMousePos4 = e.GetPosition(AFGainKnobAreaCanvas);
            AFGainKnobAreaCanvas.CaptureMouse();

            AFGainKnobBrurCanvas.Visibility = Visibility.Visible;
            _lastBlurSpeed4 = 0;
            _lastMoveTime4 = DateTime.Now;

            AFGainKnobCanvasBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            AFGainKnobCanvasBlurEffect.Radius = 0;
        }

        // 1. Add this field at the top of your class to track the last update time
        private DateTime _lastKnobUpdateTime = DateTime.MinValue;
        private void AFGainKnobAreaCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging) return;
            e.Handled = true;

            // --- TIME THROTTLE START ---
            // Only allow changes every 50 milliseconds (adjust this to change speed)
            if ((DateTime.Now - _lastKnobUpdateTime).TotalMilliseconds < 50)
            {
                return; // Too soon! Ignore this mouse twitch.
            }
            // --- TIME THROTTLE END ---

            Point pos = e.GetPosition(AFGainKnobAreaCanvas);
            double deltaY = _lastMousePos4.Y - pos.Y;

            if (DateTime.Now > (AFGainKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                // Now we can use a very simple modifier because the events are spaced out
                double controlledDelta = deltaY * 0.5;

                ApplyKnobInput4(controlledDelta);

                // Update the timestamp *only* when a valid movement happens
                _lastKnobUpdateTime = DateTime.Now;
            }

            ProcessKnobRotation(ref _lastBlurSpeed4, ref _blurImpulse4, ref _lastMoveTime4, AFGainKnobBrurCanvas, deltaY);
            SignifyMovement(AFGainKnobBrurCanvas, _blurTimer4);

            _lastMousePos4 = pos;
        }
        public int lastAFGain = 100;
        private async void AFGainKnobAreaCanvas_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            // CRITICAL FIX: These MUST happen every time the mouse is released, 
            // otherwise a fast click leaves the canvas permanently dragging!
            e.Handled = true;
            isDragging = false;
            AFGainKnobAreaCanvas.ReleaseMouseCapture();

            // Check if it was a genuine long press/drag or just a quick click
            if (DateTime.Now > (AFGainKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                // --- WE WERE DRAGGING ---
                // Kill tracking properties instantly so decay steps drop cleanly straight to 0
                _lastBlurSpeed4 = 0;
                _blurImpulse4 = 0;

                if (_blurTimer4 != null && !_blurTimer4.IsEnabled)
                {
                    _blurTimer4.Start();
                }
            }
            else
            {
                if (FT891S_CatManager.currentRadioState.AFGain > 0 && FT891S_CatManager.currentRadioState.AFGain < 255)
                {
                    lastAFGain = FT891S_CatManager.currentRadioState.AFGain;

                    FT891S_CatManager.currentRadioState.AFGain = 0;
                    AFGainTextBlock.Foreground = new SolidColorBrush(Colors.Red);
                    await _catManager.SendCatCommandAsync("AG", new object[] { 0, 0 }, _catManager.OutGoingDataLoopDelay);
                }
                else
                {
                    FT891S_CatManager.currentRadioState.AFGain = lastAFGain;
                    AFGainTextBlock.Foreground = new SolidColorBrush(Colors.White);
                    await _catManager.SendCatCommandAsync("AG", new object[] { 0, lastAFGain }, _catManager.OutGoingDataLoopDelay);
                }

                // --- WE CLICKED ---
                if (ConsoleDebugLevel == ConsoleDebugLevels.CurrentDebug)
                {
                    Log.Debug("AFGainKnobAreaCanvas_MouseLeftButtonDown (Triggered via fast-click threshold) = " + lastAFGain);
                    Log.Debug(FT891S_CatManager.currentRadioState.AFGain);
                }

                // Hide the blur canvas since we didn't actually spin the knob
                AFGainKnobBrurCanvas.Visibility = Visibility.Collapsed;
            }
        }

        private void SelectionKnobAreaCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;

            if (!isDragging)
                _lastBlurSpeed2 = 0;

            double delta = (e.Delta > 0 ? 1 : -1) * 6.0;
            ApplyKnobInput2(delta);

            if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.FunctionMenu)
            {
                if (delta > 0)
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoRight);
                else
                    FunctionMenuClass.ChangeFunctionMenu(MenuDirections.GoLeft);
            }
            else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.MainWaterfall)
            {
                FunctionMenuClass.SetFunctionMenuSelectedItemLevel(delta, FunctionValueTextBlock);
                //simulatedWaterfall.DoScrollBasedOnCursorMode(delta);
            }
            else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.NoiseFilters)
            {
                FunctionMenuClass.SetFunctionMenuSelectedItemLevel(delta, FunctionValueTextBlock);
            }

            _blurImpulse2 += Math.Abs(delta) * 0.8;
            if (_blurImpulse2 > 6.0)
                _blurImpulse2 = 6.0;

            SignifyMovement(SelectionKnobBrurCanvas, _blurTimer2);
        }

        DateTime SelectionKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.MinValue;

        private void SelectionKnobAreaCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            SelectionKnobAreaCanvas_PreviewMouseDown_DateTime = DateTime.Now;

            e.Handled = true;
            isDragging = true;

            _lastMousePos2 = e.GetPosition(SelectionKnobAreaCanvas);
            SelectionKnobAreaCanvas.CaptureMouse();

            SelectionKnobBrurCanvas.Visibility = Visibility.Visible;
            _lastBlurSpeed2 = 0;
            _lastMoveTime2 = DateTime.Now;

            SelectionKnobCanvasBlurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            SelectionKnobCanvasBlurEffect.Radius = 0;
        }

        private void SelectionKnobAreaCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging) return;
            e.Handled = true;

            Point pos = e.GetPosition(SelectionKnobAreaCanvas);
            double deltaY = _lastMousePos2.Y - pos.Y;

            if (DateTime.Now > (SelectionKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                ApplyKnobInput2(deltaY); // Your specific business logic
                ProcessKnobRotation(ref _lastBlurSpeed2, ref _blurImpulse2, ref _lastMoveTime2, SelectionKnobBrurCanvas, deltaY);
                SignifyMovement(SelectionKnobBrurCanvas, _blurTimer2);
            }
            _lastMousePos2 = pos;
        }

        private void SelectionKnobAreaCanvas_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            // CRITICAL FIX: These MUST happen every time the mouse is released, 
            // otherwise a fast click leaves the canvas permanently dragging!
            e.Handled = true;
            isDragging = false;
            SelectionKnobAreaCanvas.ReleaseMouseCapture();

            // Check if it was a genuine long press/drag or just a quick click
            if (DateTime.Now > (SelectionKnobAreaCanvas_PreviewMouseDown_DateTime + TimeSpan.FromMilliseconds(250)))
            {
                // --- WE WERE DRAGGING ---
                // Kill tracking properties instantly so decay steps drop cleanly straight to 0
                _lastBlurSpeed2 = 0;
                _blurImpulse2 = 0;

                if (_blurTimer2 != null && !_blurTimer2.IsEnabled)
                {
                    _blurTimer2.Start();
                }
            }
            else
            {
                if (tranceiverDisplayModes.CurrentTransceiverMode.ID != TransceiverModes.FunctionMenu)
                {
                    TabControlCanvas.Visibility = Visibility.Hidden;
                    DefaultCanvas.Visibility = Visibility.Hidden;
                    FunctioMenuTabCanvas.Visibility = Visibility.Visible;

                    tranceiverDisplayModes.LastTransceiverMode = tranceiverDisplayModes.CurrentTransceiverMode;

                    tranceiverDisplayModes.ToggleTransceiverMode(TransceiverModes.FunctionMenu);
                }
                else if (tranceiverDisplayModes.CurrentTransceiverMode.ID == TransceiverModes.FunctionMenu)
                {
                    TabControlCanvas.Visibility = Visibility.Visible;
                    DefaultCanvas.Visibility = Visibility.Visible;
                    FunctioMenuTabCanvas.Visibility = Visibility.Hidden;

                    tranceiverDisplayModes.SwitchToTransceiverMode(tranceiverDisplayModes.LastTransceiverMode.ID);

                    if (FunctionMenuClass.FunctionMenuSelectedItem > FunctionMenuClass.FunctionModeMaxFunction)
                    {
                        // if not on a valid adjustable parameter, just default to 1st element in the list which is LEVEL
                        FunctionMenuClass.GetBorderByTag(0);
                        FunctionModeLabel.Content = FunctionMenuClass.GetName(0);
                    }
                }

                // --- WE CLICKED ---
                if (ConsoleDebugLevel == ConsoleDebugLevels.All)
                {
                    Log.Debug("SelectionKnobAreaCanvas_MouseLeftButtonDown (Triggered via fast-click threshold)");
                }

                // Hide the blur canvas since we didn't actually spin the knob
                SelectionKnobBrurCanvas.Visibility = Visibility.Collapsed;
            }
        }

    }
}
