using MahApps.Metro.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using static YAESU_FT_891_Front_End.SimulatedWaterfall;
using static YAESU_FT_891_Front_End.Animations;

namespace YAESU_FT_891_Front_End
{
    public class SimulatedWaterfall
    {
        public struct SimulatedWaterfallButtons
        {
            public const byte CENTER = 0;
            public const byte _3DSS = 1;
            public const byte MULTI = 2;
            public const byte EXPAND = 3;
            public const byte SPAN = 4;
            public const byte SPEED = 5;
            public const byte START = 6;
            public const byte STOP = 7;
        }

        public struct FrequencySpans
        {
            public const byte _1K = 0;
            public const byte _2K = 1;
            public const byte _5K = 2;
            public const byte _10K = 3;
            public const byte _20K = 4;
            public const byte _50K = 5;
            public const byte _100K = 6;
            public const byte _200K = 7;
            public const byte _500K = 8;
            public const byte _1000K = 9;
        }
        public struct Speeds
        {
            public const byte Slow1 = 0;
            public const byte Slow2 = 1;
            public const byte Fast1 = 2;
            public const byte Fast2 = 3;
            public const byte Fast3 = 4;
            public const byte Stop = 5;
        }

        public struct CursorModes
        {
            public const byte Center = 0;
            public const byte Cursor = 1;
            public const byte Fix = 2;
        }

        public struct Cursors
        {
            public const byte GreenCursor = 0;
            public const byte RedCursor = 1;
        }

        public static byte currentFrequencySpan = FrequencySpans._50K;
        public static long currentFrequencySpanHz = 50000;
        public static Double currentFrequencySpanRectangleWidth = 3;
        public static Double currentBandScopeSpriteRectangleWidth = 10;

        public static byte currentSpeed = Speeds.Fast1;
        public static byte currentCursorMode = CursorModes.Center;
        public const Double GreenCursorCenterPosition = 313;
        public const Double RedCursorCenterPosition = 313;
        public static Double currentGreenCursorPosition = GreenCursorCenterPosition;
        public static Double currentRedCursorPosition = RedCursorCenterPosition;
        public bool maxLeftPositionReached = false;
        public bool maxRightPositionReached = false;

        // Frozen, shared brushes for the SPAN/SPEED selector chips.
        // Freezing makes them immutable/thread-safe and avoids allocating a new
        // SolidColorBrush on every reset/highlight pass.
        private static readonly SolidColorBrush LightGrayBrush = CreateFrozenBrush(Colors.LightGray);
        private static readonly SolidColorBrush BlackBrush = CreateFrozenBrush(Colors.Black);
        private static readonly SolidColorBrush DodgerBlueBrush = CreateFrozenBrush(Colors.DodgerBlue);
        private static readonly SolidColorBrush WhiteBrush = CreateFrozenBrush(Colors.White);

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        // Single-instance gate for the red-cursor extra stem so at most one
        // animated stem exists at a time during fast tuning.
        private Polygon currentRedCursorExtraStem;

        MainWindow mainWindow;
        FrequencyManagement frequencyManagement;

        public SimulatedWaterfall(MainWindow mainWindow, FrequencyManagement frequencyManagement)
        {
            this.mainWindow = mainWindow;
            this.frequencyManagement = frequencyManagement;

            ChangeSpanFrequency(currentFrequencySpan);
            ChangeSpeed(currentSpeed);
            ChangeCursorMode(CursorModes.Cursor);
            ChangeCursorPosition(Cursors.GreenCursor, currentGreenCursorPosition);
            ChangeCursorPosition(Cursors.RedCursor, currentRedCursorPosition);
            ChangeCursorMode(CursorModes.Center);
        }

        public void DoScrollBasedOnCursorMode(Double delta)
        {
            switch(currentCursorMode)
            {
                case CursorModes.Center:
                    ChangeSpanLegends(currentFrequencySpan);
                    break;
                case CursorModes.Cursor:
                    ScrollPointer(delta);
                    break;
            }
        }
        private void ScrollPointer(Double delta)
        {
            double step = currentCursorPixelStep;

            double nextPosition = currentRedCursorPosition;

            if (delta > 0)
                nextPosition += step;
            else
                nextPosition -= step;

            bool hitLeftEdge = false;
            bool hitRightEdge = false;

            if (nextPosition <= 0)
            {
                nextPosition = 0;
                hitLeftEdge = true;
            }
            else if (nextPosition >= SpectrumWidthPixels)
            {
                nextPosition = SpectrumWidthPixels;
                hitRightEdge = true;
            }

            currentRedCursorPosition = nextPosition;

            ChangeCursorPosition(Cursors.GreenCursor, currentRedCursorPosition);

            ChangeCursorPosition(Cursors.RedCursor, currentRedCursorPosition);

            long spanHz = GetSpanHz(currentFrequencySpan);

            long freqStepHz = spanHz / 4;

            if (delta > 0 && hitRightEdge)
            {
                long _currentFrequency = frequencyManagement.GetFrequency(MemorySlot.MemorySlots.VFO_A, null);
                _currentFrequency += freqStepHz;
                frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, _currentFrequency, mainWindow.MainFrequencyTextBlock);
                maxRightPositionReached = true;
                maxLeftPositionReached = false;
            }
            else if (delta < 0 && hitLeftEdge)
            {
                long _currentFrequency = frequencyManagement.GetFrequency(MemorySlot.MemorySlots.VFO_A, null);
                _currentFrequency -= freqStepHz;
                frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, _currentFrequency, mainWindow.MainFrequencyTextBlock);
                maxLeftPositionReached = true;
                maxRightPositionReached = false;
            }
            else
            {
                maxLeftPositionReached = false;
                maxRightPositionReached = false;
            }

            ChangeSpanLegends(currentFrequencySpan);
        }

        public long GetSpanHz(byte span)
        {
            switch (span)
            {
                case FrequencySpans._1K: return 1000;
                case FrequencySpans._2K: return 2000;
                case FrequencySpans._5K: return 5000;
                case FrequencySpans._10K: return 10000;
                case FrequencySpans._20K: return 20000;
                case FrequencySpans._50K: return 50000;
                case FrequencySpans._100K: return 100000;
                case FrequencySpans._200K: return 200000;
                case FrequencySpans._500K: return 500000;
                case FrequencySpans._1000K: return 1000000;
                default: return 50000;
            }
        }
        public void ButtonSelection(byte buttonClicked)
        {
            switch (buttonClicked)
            {
                case SimulatedWaterfallButtons.CENTER:
                    if (currentCursorMode < 2)
                        currentCursorMode++;
                    else
                        currentCursorMode = 0;

                    ChangeCursorMode(currentCursorMode);
                    break;
                case SimulatedWaterfallButtons._3DSS:
                    break;
                case SimulatedWaterfallButtons.MULTI:
                    break;
                case SimulatedWaterfallButtons.EXPAND:
                    break;
                case SimulatedWaterfallButtons.SPAN:
                    mainWindow._1kBorder.Background = LightGrayBrush;
                    mainWindow._1kTextBlock.Foreground = BlackBrush;

                    mainWindow._2kBorder.Background = LightGrayBrush;
                    mainWindow._2kTextBlock.Foreground = BlackBrush;

                    mainWindow._5kBorder.Background = LightGrayBrush;
                    mainWindow._5kTextBlock.Foreground = BlackBrush;

                    mainWindow._10kBorder.Background = LightGrayBrush;
                    mainWindow._10kTextBlock.Foreground = BlackBrush;

                    mainWindow._20kBorder.Background = LightGrayBrush;
                    mainWindow._20kTextBlock.Foreground = BlackBrush;

                    mainWindow._50kBorder.Background = LightGrayBrush;
                    mainWindow._50kTextBlock.Foreground = BlackBrush;

                    mainWindow._100kBorder.Background = LightGrayBrush;
                    mainWindow._100kTextBlock.Foreground = BlackBrush;

                    mainWindow._200kBorder.Background = LightGrayBrush;
                    mainWindow._200kTextBlock.Foreground = BlackBrush;

                    mainWindow._500kBorder.Background = LightGrayBrush;
                    mainWindow._500kTextBlock.Foreground = BlackBrush;

                    mainWindow._1000kBorder.Background = LightGrayBrush;
                    mainWindow._1000kTextBlock.Foreground = BlackBrush;
                    
                    switch (currentFrequencySpan)
                    {
                        case FrequencySpans._1K:
                            mainWindow._1kBorder.Background = DodgerBlueBrush;
                            mainWindow._1kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._2K:
                            mainWindow._2kBorder.Background = DodgerBlueBrush;
                            mainWindow._2kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._5K:
                            mainWindow._5kBorder.Background = DodgerBlueBrush;
                            mainWindow._5kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._10K:
                            mainWindow._10kBorder.Background = DodgerBlueBrush;
                            mainWindow._10kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._20K:
                            mainWindow._20kBorder.Background = DodgerBlueBrush;
                            mainWindow._20kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._50K:
                            mainWindow._50kBorder.Background = DodgerBlueBrush;
                            mainWindow._50kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._100K:
                            mainWindow._100kBorder.Background = DodgerBlueBrush;
                            mainWindow._100kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._200K:
                            mainWindow._200kBorder.Background = DodgerBlueBrush;
                            mainWindow._200kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._500K:
                            mainWindow._500kBorder.Background = DodgerBlueBrush;
                            mainWindow._500kTextBlock.Foreground = WhiteBrush;
                            break;
                        case FrequencySpans._1000K:
                            mainWindow._1000kBorder.Background = DodgerBlueBrush;
                            mainWindow._1000kTextBlock.Foreground = WhiteBrush;
                            break;
                        default:
                            currentFrequencySpan = FrequencySpans._50K;
                            mainWindow._50kBorder.Background = DodgerBlueBrush;
                            mainWindow._50kTextBlock.Foreground = WhiteBrush;
                            break;
                    }

                    if (mainWindow.SpanPopupWindowBorder.Visibility != Visibility.Visible)
                    {
                        // 1. Instant Show: Make it visible and reset opacity to full
                        mainWindow.SpanPopupWindowBorder.Visibility = Visibility.Visible;
                        mainWindow.SpanPopupWindowBorder.Opacity = 1.0;
                    }
                    else
                    {
                        FadeOutBorderWindow(mainWindow.SpanPopupWindowBorder, 0);
                    }
                    break;
                case SimulatedWaterfallButtons.SPEED:
                    mainWindow.Slow1Border.Background = LightGrayBrush;
                    mainWindow.Slow1TextBlock.Foreground = BlackBrush;

                    mainWindow.Slow2Border.Background = LightGrayBrush;
                    mainWindow.Slow2TextBlock.Foreground = BlackBrush;

                    mainWindow.Fast1Border.Background = LightGrayBrush;
                    mainWindow.Fast1TextBlock.Foreground = BlackBrush;

                    mainWindow.Fast2Border.Background = LightGrayBrush;
                    mainWindow.Fast2TextBlock.Foreground = BlackBrush;

                    mainWindow.Fast3Border.Background = LightGrayBrush;
                    mainWindow.Fast3TextBlock.Foreground = BlackBrush;

                    mainWindow.StopBorder.Background = LightGrayBrush;
                    mainWindow.StopTextBlock.Foreground = BlackBrush;

                    switch (currentSpeed)
                    {
                        case Speeds.Slow1:
                            mainWindow.Slow1Border.Background = DodgerBlueBrush;
                            mainWindow.Slow1TextBlock.Foreground = WhiteBrush;
                            break;
                        case Speeds.Slow2:
                            mainWindow.Slow2Border.Background = DodgerBlueBrush;
                            mainWindow.Slow2TextBlock.Foreground = WhiteBrush;
                            break;
                        case Speeds.Fast1:
                            mainWindow.Fast1Border.Background = DodgerBlueBrush;
                            mainWindow.Fast1TextBlock.Foreground = WhiteBrush;
                            break;
                        case Speeds.Fast2:
                            mainWindow.Fast2Border.Background = DodgerBlueBrush;
                            mainWindow.Fast2TextBlock.Foreground = WhiteBrush;
                            break;
                        case Speeds.Fast3:
                            mainWindow.Fast3Border.Background = DodgerBlueBrush;
                            mainWindow.Fast3TextBlock.Foreground = WhiteBrush;
                            break;
                        case Speeds.Stop:
                            mainWindow.StopBorder.Background = DodgerBlueBrush;
                            mainWindow.StopTextBlock.Foreground = WhiteBrush;
                            break;
                        default:
                            currentSpeed = Speeds.Fast1;
                            mainWindow.Fast1Border.Background = DodgerBlueBrush;
                            mainWindow.Fast1TextBlock.Foreground = WhiteBrush;
                            break;
                    }

                    if (mainWindow.SpeedPopupWindowBorder.Visibility != Visibility.Visible)
                    {
                        // 1. Instant Show: Make it visible and reset opacity to full
                        mainWindow.SpeedPopupWindowBorder.Visibility = Visibility.Visible;
                        mainWindow.SpeedPopupWindowBorder.Opacity = 1.0;
                    }
                    else
                    {
                        FadeOutBorderWindow(mainWindow.SpeedPopupWindowBorder, 0);
                    }
                    break;
                case SimulatedWaterfallButtons.START:
                    mainWindow.waterFallSweep.ScopeOnOff = false;
                    _ = mainWindow.waterFallSweep.ToggleSweepOnOff().ContinueWith(t => YAESU_FT_891_Front_End.Log.Debug(t.Exception?.Message), TaskContinuationOptions.OnlyOnFaulted);
                    break;
                case SimulatedWaterfallButtons.STOP:
                    mainWindow.waterFallSweep.ScopeOnOff = true;
                    _ = mainWindow.waterFallSweep.ToggleSweepOnOff().ContinueWith(t => YAESU_FT_891_Front_End.Log.Debug(t.Exception?.Message), TaskContinuationOptions.OnlyOnFaulted);
                    break;
                default:

                    break;
            }
        }

        public void ChangeSpanFrequency(byte frequencySpan)
        {
            mainWindow._1kBorder.Background = LightGrayBrush;
            mainWindow._1kTextBlock.Foreground = BlackBrush;

            mainWindow._2kBorder.Background = LightGrayBrush;
            mainWindow._2kTextBlock.Foreground = BlackBrush;

            mainWindow._5kBorder.Background = LightGrayBrush;
            mainWindow._5kTextBlock.Foreground = BlackBrush;

            mainWindow._10kBorder.Background = LightGrayBrush;
            mainWindow._10kTextBlock.Foreground = BlackBrush;

            mainWindow._20kBorder.Background = LightGrayBrush;
            mainWindow._20kTextBlock.Foreground = BlackBrush;

            mainWindow._50kBorder.Background = LightGrayBrush;
            mainWindow._50kTextBlock.Foreground = BlackBrush;

            mainWindow._100kBorder.Background = LightGrayBrush;
            mainWindow._100kTextBlock.Foreground = BlackBrush;

            mainWindow._200kBorder.Background = LightGrayBrush;
            mainWindow._200kTextBlock.Foreground = BlackBrush;

            mainWindow._500kBorder.Background = LightGrayBrush;
            mainWindow._500kTextBlock.Foreground = BlackBrush;

            mainWindow._1000kBorder.Background = LightGrayBrush;
            mainWindow._1000kTextBlock.Foreground = BlackBrush;

            switch (frequencySpan)
            {
                case FrequencySpans._1K:
                    currentFrequencySpan = FrequencySpans._1K;
                    currentFrequencySpanHz = 1000;
                    currentFrequencySpanRectangleWidth = 276;
                    currentBandScopeSpriteRectangleWidth = 800;
                    mainWindow._1kBorder.Background = DodgerBlueBrush;
                    mainWindow._1kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "1kHz";
                    break;
                case FrequencySpans._2K:
                    currentFrequencySpan = FrequencySpans._2K;
                    currentFrequencySpanHz = 2000;
                    currentFrequencySpanRectangleWidth = 138;
                    currentBandScopeSpriteRectangleWidth = 700;
                    mainWindow._2kBorder.Background = DodgerBlueBrush;
                    mainWindow._2kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "2kHz";
                    break;
                case FrequencySpans._5K:
                    currentFrequencySpan = FrequencySpans._5K;
                    currentFrequencySpanHz = 5000;
                    currentFrequencySpanRectangleWidth = 56;
                    currentBandScopeSpriteRectangleWidth = 600;
                    mainWindow._5kBorder.Background = DodgerBlueBrush;
                    mainWindow._5kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "5kHz";
                    break;
                case FrequencySpans._10K:
                    currentFrequencySpan = FrequencySpans._10K;
                    currentFrequencySpanHz = 10000;
                    currentFrequencySpanRectangleWidth = 28;
                    currentBandScopeSpriteRectangleWidth =300;
                    mainWindow._10kBorder.Background = DodgerBlueBrush;
                    mainWindow._10kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "10kHz";
                    break;
                case FrequencySpans._20K:
                    currentFrequencySpan = FrequencySpans._20K;
                    currentFrequencySpanHz = 20000;
                    currentFrequencySpanRectangleWidth = 15;
                    currentBandScopeSpriteRectangleWidth = 150;
                    mainWindow._20kBorder.Background = DodgerBlueBrush;
                    mainWindow._20kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "20kHz";
                    break;
                case FrequencySpans._50K:
                    currentFrequencySpan = FrequencySpans._50K;
                    currentFrequencySpanHz = 50000;
                    currentFrequencySpanRectangleWidth = 6;
                    currentBandScopeSpriteRectangleWidth = 70;
                    mainWindow._50kBorder.Background = DodgerBlueBrush;
                    mainWindow._50kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "50kHz";
                    break;
                case FrequencySpans._100K:
                    currentFrequencySpan = FrequencySpans._100K;
                    currentFrequencySpanHz = 100000;
                    currentFrequencySpanRectangleWidth = 3;
                    currentBandScopeSpriteRectangleWidth = 35;
                    mainWindow._100kBorder.Background = DodgerBlueBrush;
                    mainWindow._100kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "100kHz";
                    break;
                case FrequencySpans._200K:
                    currentFrequencySpan = FrequencySpans._200K;
                    currentFrequencySpanHz = 200000;
                    currentFrequencySpanRectangleWidth = 2;
                    currentBandScopeSpriteRectangleWidth = 18;
                    mainWindow._200kBorder.Background = DodgerBlueBrush;
                    mainWindow._200kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "200kHz";
                    break;
                case FrequencySpans._500K:
                    currentFrequencySpan = FrequencySpans._500K;
                    currentFrequencySpanHz = 500000;
                    currentFrequencySpanRectangleWidth = 0.8;
                    currentBandScopeSpriteRectangleWidth = 9;
                    mainWindow._500kBorder.Background = DodgerBlueBrush;
                    mainWindow._500kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "500kHz";
                    break;
                case FrequencySpans._1000K:
                    currentFrequencySpan = FrequencySpans._1000K;
                    currentFrequencySpanHz = 1000000;
                    currentFrequencySpanRectangleWidth = 0.4;
                    currentBandScopeSpriteRectangleWidth = 4.5;
                    mainWindow._1000kBorder.Background = DodgerBlueBrush;
                    mainWindow._1000kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "1000kHz";
                    break;
                default:
                    currentFrequencySpan = FrequencySpans._50K;
                    currentFrequencySpanHz = 50000;
                    currentFrequencySpanRectangleWidth = 6;
                    currentBandScopeSpriteRectangleWidth = 70;
                    mainWindow._50kBorder.Background = DodgerBlueBrush;
                    mainWindow._50kTextBlock.Foreground = WhiteBrush;
                    mainWindow.FrequencySpanTextBlock.Text = "50kHz";
                    break;
            }

            ChangeSpanLegends(currentFrequencySpan);

            FadeOutBorderWindow(mainWindow.SpanPopupWindowBorder);
        }
        public void ChangeSpeed(byte speed)
        {
            mainWindow.Slow1Border.Background = LightGrayBrush;
            mainWindow.Slow1TextBlock.Foreground = BlackBrush;

            mainWindow.Slow2Border.Background = LightGrayBrush;
            mainWindow.Slow2TextBlock.Foreground = BlackBrush;

            mainWindow.Fast1Border.Background = LightGrayBrush;
            mainWindow.Fast1TextBlock.Foreground = BlackBrush;

            mainWindow.Fast2Border.Background = LightGrayBrush;
            mainWindow.Fast2TextBlock.Foreground = BlackBrush;

            mainWindow.Fast3Border.Background = LightGrayBrush;
            mainWindow.Fast3TextBlock.Foreground = BlackBrush;

            mainWindow.StopBorder.Background = LightGrayBrush;
            mainWindow.StopTextBlock.Foreground = BlackBrush;

            switch (speed)
            {
                case Speeds.Slow1:
                    currentSpeed = Speeds.Slow1;
                    mainWindow.Slow1Border.Background = DodgerBlueBrush;
                    mainWindow.Slow1TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "SLOW1";
                    break;
                case Speeds.Slow2:
                    currentSpeed = Speeds.Slow2;
                    mainWindow.Slow2Border.Background = DodgerBlueBrush;
                    mainWindow.Slow2TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "SLOW2";
                    break;
                case Speeds.Fast1:
                    currentSpeed = Speeds.Fast1;
                    mainWindow.Fast1Border.Background = DodgerBlueBrush;
                    mainWindow.Fast1TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "FAST1";
                    break;
                case Speeds.Fast2:
                    currentSpeed = Speeds.Fast2;
                    mainWindow.Fast2Border.Background = DodgerBlueBrush;
                    mainWindow.Fast2TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "FAST2";
                    break;
                case Speeds.Fast3:
                    currentSpeed = Speeds.Fast3;
                    mainWindow.Fast3Border.Background = DodgerBlueBrush;
                    mainWindow.Fast3TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "FAST3";
                    break;
                case Speeds.Stop:
                    currentSpeed = Speeds.Stop;
                    mainWindow.StopBorder.Background = DodgerBlueBrush;
                    mainWindow.StopTextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "STOP";
                    break;
                default:
                    currentSpeed = Speeds.Fast1;
                    mainWindow.Fast1Border.Background = DodgerBlueBrush;
                    mainWindow.Fast1TextBlock.Foreground = WhiteBrush;
                    mainWindow.SpeedTextBlock.Text = "FAST1";
                    break;
            }

            FadeOutBorderWindow(mainWindow.SpeedPopupWindowBorder);
        }

        public const double SpectrumWidthPixels = 600.0;
        public double currentCursorPixelStep;

        public void ChangeSpanLegends(byte span)
        {
            // 1. Map the span byte to its actual numeric Hz value
            long spanHz;
            switch (span)
            {
                case FrequencySpans._1K: spanHz = 1000; break;
                case FrequencySpans._2K: spanHz = 2000; break;
                case FrequencySpans._5K: spanHz = 5000; break;
                case FrequencySpans._10K: spanHz = 10000; break;
                case FrequencySpans._20K: spanHz = 20000; break;
                case FrequencySpans._50K: spanHz = 50000; break;
                case FrequencySpans._100K: spanHz = 100000; break;
                case FrequencySpans._200K: spanHz = 200000; break;
                case FrequencySpans._500K: spanHz = 500000; break;
                case FrequencySpans._1000K: spanHz = 1000000; break;
                default: spanHz = 50000; break;
            }

            // 2. Calculate the interval step size using integer math
            long stepHz = spanHz / 4;

            // 3. Collect UI references into an array
            var labels = new[] {
                mainWindow.SpanLabel1TextBlock,
                mainWindow.SpanLabel2TextBlock,
                mainWindow.SpanLabel3TextBlock,
                mainWindow.SpanLabel4TextBlock,
                mainWindow.SpanLabel5TextBlock
            };

            if (currentCursorMode == CursorModes.Center)
            {
                // Generates relative offsets: -400, -200, 14.252.000, +200, +400 (for 1K span)
                labels[0].Text = string.Format("-{0}", FormatOffset(stepHz * 2));
                labels[1].Text = string.Format("-{0}", FormatOffset(stepHz));
                labels[2].Text = frequencyManagement.FormatFrequency(frequencyManagement.GetFrequency(MemorySlot.MemorySlots.VFO_A, null));
                labels[3].Text = string.Format("+{0}", FormatOffset(stepHz));
                labels[4].Text = string.Format("+{0}", FormatOffset(stepHz * 2));
            }
            else if (currentCursorMode == CursorModes.Cursor)
            {
                long freq = frequencyManagement.GetFrequency(MemorySlot.MemorySlots.VFO_A, null);

                // Which label index should display the current frequency?
                // normal = center, left edge = left-most, right edge = right-most
                int anchorIndex = 2;

                if (maxLeftPositionReached)
                    anchorIndex = 0;
                else if (maxRightPositionReached)
                    anchorIndex = 4;

                for (int i = 0; i < labels.Length; i++)
                {
                    long offset = (i - anchorIndex) * stepHz;
                    long targetFreq = freq + offset;

                    labels[i].Text = frequencyManagement.FormatFrequency(targetFreq);
                }
            }

            // 4. Update the cursor pixel step (keeps double precision for the UI calculation)
            currentCursorPixelStep = (SpectrumWidthPixels / (double)spanHz) * 1000.0;
        }

        // Helper method adjusted for long inputs
        private string FormatOffset(long hz)
        {
            return hz >= 1000 ? string.Format("{0}k", hz / 1000) : hz.ToString();
        }

        private void ChangeCursorMode(byte cursorMode)
        {
            switch (cursorMode)
            {
                case CursorModes.Center:
                    currentCursorMode = CursorModes.Center;
                    mainWindow.CursorModeTextBlock.Text = "CENTER";
                    mainWindow.GreenCursorCanvas.Visibility = Visibility.Collapsed;
                    mainWindow.RedCursorCanvas.Visibility = Visibility.Visible;
                    break;
                case CursorModes.Cursor:
                    currentCursorMode = CursorModes.Cursor;
                    mainWindow.CursorModeTextBlock.Text = "CURSOR";
                    mainWindow.GreenCursorCanvas.Visibility = Visibility.Visible;
                    mainWindow.RedCursorCanvas.Visibility = Visibility.Visible;
                    break;
                case CursorModes.Fix:
                    currentCursorMode = CursorModes.Fix;
                    mainWindow.CursorModeTextBlock.Text = "FIX";
                    mainWindow.GreenCursorCanvas.Visibility = Visibility.Collapsed;
                    mainWindow.RedCursorCanvas.Visibility = Visibility.Collapsed;
                    break;
                default:
                    currentCursorMode = CursorModes.Center;
                    mainWindow.CursorModeTextBlock.Text = "CENTER";
                    mainWindow.GreenCursorCanvas.Visibility = Visibility.Collapsed;
                    mainWindow.RedCursorCanvas.Visibility = Visibility.Visible;
                    break;
            }
            ChangeCursorPosition(SimulatedWaterfall.Cursors.GreenCursor, GreenCursorCenterPosition);
            ChangeCursorPosition(SimulatedWaterfall.Cursors.RedCursor, RedCursorCenterPosition);
        }
        public void ChangeCursorPosition(byte cursor, Double position)
        {
            Double maxLeftPosition = 14;
            Double maxRightPosition = 613;
            Double finalPosition = position;

            maxLeftPositionReached = false;
            maxRightPositionReached = false;

            mainWindow.LeftHandStopIndicatorCanvas.Visibility = Visibility.Collapsed;
            mainWindow.RightHandStopIndicatorCanvas.Visibility = Visibility.Collapsed;

            if (position <= maxLeftPosition)
            { 
                mainWindow.LeftHandStopIndicatorCanvas.Visibility = Visibility.Visible;
                maxLeftPositionReached = true;
            }
            else if (position >= maxRightPosition)
            {    
                mainWindow.RightHandStopIndicatorCanvas.Visibility = Visibility.Visible;
                maxRightPositionReached = true;
            }

            switch (cursor)
            {
                case Cursors.GreenCursor: 
                    if (maxLeftPositionReached == false && maxRightPositionReached == false)
                    {
                        Canvas.SetLeft(mainWindow.GreenCursorCanvas, finalPosition);
                        currentGreenCursorPosition = finalPosition;
                    }
                    // Update frequency based on Green Cursor's new location
                    UpdateCurrentFrequencyFromCursor(currentGreenCursorPosition);  
                    break;
                case Cursors.RedCursor:       
                    if (maxLeftPositionReached == false && maxRightPositionReached == false)
                    {
                        Canvas.SetLeft(mainWindow.RedCursorCanvas, finalPosition);
                        currentRedCursorPosition = finalPosition;
                    }
                    // Update frequency based on Red Cursor's new location
                    UpdateCurrentFrequencyFromCursor(currentRedCursorPosition);     
                    break;
                default:
                    if (maxLeftPositionReached == false && maxRightPositionReached == false)
                    {
                        Canvas.SetLeft(mainWindow.GreenCursorCanvas, GreenCursorCenterPosition);
                        Canvas.SetLeft(mainWindow.RedCursorCanvas, RedCursorCenterPosition);
                        currentGreenCursorPosition = GreenCursorCenterPosition;
                        currentRedCursorPosition = RedCursorCenterPosition;
                    }
                    // Reset back to center frequency
                    UpdateCurrentFrequencyFromCursor(RedCursorCenterPosition);
                    break;
            }
            _ = AnimateRedCursorExtension(mainWindow.RedCursorCanvas, 59);
        }
        public void ChangeSpanCenterFrequency(long centerFrequency)
        {
            if(currentCursorMode == CursorModes.Center)
                mainWindow.SpanLabel3TextBlock.Text = frequencyManagement.FormatFrequency(centerFrequency);

            _ = AnimateRedCursorExtension(mainWindow.RedCursorCanvas, 59);
        }

        private const double CenterPixel = 313.0;
        // 14.252.000 Hz center baseline from your labels
        private const double CenterFrequencyHz = 14252000.0;

        public void UpdateCurrentFrequencyFromCursor(double cursorPosition)
        {
            // 1. How far is the cursor from the center in pixels?
            double pixelOffset = cursorPosition - CenterPixel;

            // 2. Prevent division by zero if currentCursorPixelStep isn't initialized
            if (currentCursorPixelStep <= 0) return;

            // 3. Calculate how many 1 kHz steps this pixel distance represents
            double numberOfSteps = pixelOffset / currentCursorPixelStep;

            // 4. Multiply steps by 1000 Hz to get the actual frequency offset
            double frequencyOffsetHz = numberOfSteps * 1000.0;

            // 5. Update the current frequency
            frequencyManagement.SetFrequency(MemorySlot.MemorySlots.VFO_A, (long)Math.Round(CenterFrequencyHz + frequencyOffsetHz), mainWindow.MainFrequencyTextBlock);
            
            if (mainWindow.LeftHandStopIndicatorCanvas.Visibility == Visibility.Visible || mainWindow.RightHandStopIndicatorCanvas.Visibility == Visibility.Visible)
                ChangeSpanLegends(currentFrequencySpan);
        }
        
        private async Task AnimateRedCursorExtension(Canvas redCursorCanvas, double extensionHeight = 60)
        {
            // This runs as a fire-and-forget UI async continuation, so swallow and
            // log any failure rather than letting it escape onto the UI thread.
            try
            {
                if (redCursorCanvas == null)
                    return;

                // Single-instance gate: remove/stop any previous extra stem so at
                // most one animated stem exists at a time during fast tuning.
                if (currentRedCursorExtraStem != null)
                {
                    currentRedCursorExtraStem.BeginAnimation(UIElement.OpacityProperty, null);
                    redCursorCanvas.Children.Remove(currentRedCursorExtraStem);
                    currentRedCursorExtraStem = null;
                }

                var extraStem = new Polygon
                {
                    Fill = Brushes.Red,
                    Opacity = 1,
                    Points = new PointCollection
                    {
                        new Point(0, 0),
                        new Point(0, extensionHeight),
                        new Point(1, extensionHeight),
                        new Point(1, 0)
                    }
                };

                // Continue exactly from your current stem
                Canvas.SetLeft(extraStem, 7);
                Canvas.SetTop(extraStem, 45);

                redCursorCanvas.Children.Add(extraStem);
                currentRedCursorExtraStem = extraStem;

                extraStem.BeginAnimation(
                    UIElement.OpacityProperty,
                    new DoubleAnimation
                    {
                        From = 1,
                        To = 0,
                        Duration = TimeSpan.FromSeconds(2)
                    });

                // Wait until fade completes
                await Task.Delay(TimeSpan.FromSeconds(2));

                // Remove extension completely (only if it's still the current one;
                // a newer stem may have superseded it while we were waiting).
                if (ReferenceEquals(currentRedCursorExtraStem, extraStem))
                {
                    redCursorCanvas.Children.Remove(extraStem);
                    currentRedCursorExtraStem = null;
                }
            }
            catch (Exception ex)
            {
                Log.Debug(ex.Message);
            }
        }
    }
}