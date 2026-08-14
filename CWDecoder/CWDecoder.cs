using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Threading; // Added for UI safe dispatching if needed
using NAudio.Wave;

namespace CWDecoder
{
    public class CWDecoderEngine : IDisposable
    {
        public event EventHandler<string> TextDecoded;
        public event EventHandler<double> SignalPowerUpdated;

        public bool IsRunning { get; private set; }

        private WaveInEvent waveIn;
        private GoertzelDetector detector;
        private Timer flushTimer;

        // --- Timing / decode tuning constants (see ProcessTone / ProcessGap / CheckForSilenceTimeout) ---
        private const int DebounceMs = 15;                       // Ignore tone/gap transitions shorter than this (noise/artefact debounce).
        private const double DotDashThresholdMultiplier = 1.8;   // ms < dotLength*this => DOT (also the dot/char-gap boundary).
        private const double TrackingWindowMultiplier = 2.5;     // Outlier window: durations beyond dotLength*this are ignored by the estimator.
        private const double WordGapMultiplier = 4.0;            // Gaps longer than dotLength*this emit a word space.
        private const int MinDotLengthMs = 30;                   // Floor for the adaptive dot-length estimate.
        private const int ToneHistoryDepth = 15;                 // Number of recent dot durations retained for the median estimate.
        private const double DefaultThreshold = 0.020;           // Default Goertzel power level treated as "tone present".

        /// <summary>
        /// Capture sample rate in Hz. Setting this only takes effect at the next <see cref="Start"/>;
        /// changing it while running does not reconfigure the active capture.
        /// </summary>
        public int SampleRate { get; set; } = 8000;

        /// <summary>
        /// Target CW tone frequency in Hz for the Goertzel detector. Setting this only takes effect at
        /// the next <see cref="Start"/>; changing it while running does not reconfigure the active detector.
        /// </summary>
        public int TargetFrequency { get; set; } = 600;

        public double Threshold { get; set; } = DefaultThreshold;

        private bool toneState = false;

        // Reused across DataAvailable callbacks to avoid a per-buffer float[] allocation;
        // grown only when a callback delivers more samples than the current length.
        private float[] sampleBuffer;

        // Using a Stopwatch is infinitely safer than counting buffer blocks 
        // for real-time decoding, preventing block-boundary errors.
        private readonly Stopwatch stateClock = new Stopwatch();

        private readonly List<int> toneTimes = new List<int>();
        private readonly StringBuilder symbol = new StringBuilder();
        private double dotLength = 70;
        private bool wordSpaceSent = true;

        private static readonly Dictionary<string, string> morse = new Dictionary<string, string>
        {
            {".-","A"},{"-...","B"},{"-.-.","C"},{"-..","D"},{".","E"},
            {"..-.","F"},{"--.","G"},{"....","H"},{"..","I"},{".---","J"},
            {"-.-","K"},{".-..","L"},{"--","M"},{"-.","N"},{"---","O"},
            {".--.","P"},{"--.-","Q"},{".-.","R"},{"...","S"},{"-","T"},
            {"..-","U"},{"...-","V"},{".--","W"},{"-..-","X"},{"-.--","Y"},
            {"--..","Z"},
            {"-----","0"},{".----","1"},{"..---","2"},{"...--","3"},{"....-","4"},
            {".....","5"},{"-....","6"},{"--...","7"},{"---..","8"},{"----.","9"}
        };

        public void Start()
        {
            Stop();

            try
            {
                const int deviceNumber = 0;

                // Guard: if there is no capture device (or the chosen index is
                // out of range) StartRecording would throw an MmException.
                if (WaveInEvent.DeviceCount == 0 || deviceNumber >= WaveInEvent.DeviceCount)
                {
                    YAESU_FT_891_Front_End.Log.Warn("CWDecoder: no audio input device available; capture not started.");
                    return;
                }

                detector = new GoertzelDetector(SampleRate, TargetFrequency);
                toneState = false;
                symbol.Clear();
                toneTimes.Clear();
                wordSpaceSent = true;

                stateClock.Restart();

                waveIn = new WaveInEvent
                {
                    DeviceNumber = deviceNumber,
                    WaveFormat = new WaveFormat(SampleRate, 16, 1),
                    BufferMilliseconds = 10 // Low latency helps accuracy
                };

                waveIn.DataAvailable += OnAudio;
                waveIn.StartRecording();

                flushTimer = new Timer(CheckForSilenceTimeout, null, 20, 20);

                IsRunning = true;
            }
            catch (Exception ex)
            {
                // StartRecording can throw (no/busy/unsupported device). Clean up
                // the half-constructed capture and degrade gracefully rather than
                // letting the exception crash the app.
                YAESU_FT_891_Front_End.Log.Warn("CWDecoder: failed to start audio capture: " + ex.Message);
                Stop();
            }
        }

        public void Stop()
        {
            if (flushTimer != null)
            {
                flushTimer.Dispose();
                flushTimer = null;
            }

            if (waveIn != null)
            {
                waveIn.DataAvailable -= OnAudio;
                try { waveIn.StopRecording(); } catch { /* Ignore flight stop errors */ }
                waveIn.Dispose();
                waveIn = null;
            }

            stateClock.Stop();

            IsRunning = false;
        }

        private void OnAudio(object sender, WaveInEventArgs e)
        {
            // Runs on a non-UI audio thread with no ambient handler: swallow faults
            // so a bad buffer degrades the readout instead of crashing the process.
            try
            {
                int count = e.BytesRecorded / 2;
                if (count == 0) return;

                // Reuse the buffer across callbacks; only grow it when a callback is larger than before.
                if (sampleBuffer == null || sampleBuffer.Length < count)
                    sampleBuffer = new float[count];
                float[] samples = sampleBuffer;

                for (int i = 0; i < count; i++)
                {
                    short s = BitConverter.ToInt16(e.Buffer, i * 2);
                    samples[i] = s / 32768f;
                }

                double power = detector.Process(samples, count);
                SignalPowerUpdated?.Invoke(this, power);

                lock (symbol)
                {
                    bool detected = power > Threshold;

                    if (detected != toneState)
                    {
                        // Calculate exact time elapsed on this state change
                        int durationMs = (int)stateClock.ElapsedMilliseconds;
                        stateClock.Restart();

                        if (toneState)
                            ProcessTone(durationMs);
                        else
                            ProcessGap(durationMs);

                        toneState = detected;
                    }
                }
            }
            catch (Exception ex)
            {
                YAESU_FT_891_Front_End.Log.Debug("CWDecoder.OnAudio fault: " + ex.Message);
            }
        }

        private void ProcessTone(int ms)
        {
            if (ms < DebounceMs) return; // Debounce artifact noise

            if (ms < dotLength * TrackingWindowMultiplier) // Reject gross outliers outside the tracking window
            {
                // Only DOTs feed the estimator; dashes would skew the median dot length upward.
                if (ms < dotLength * DotDashThresholdMultiplier)
                {
                    toneTimes.Add(ms);
                    if (toneTimes.Count > ToneHistoryDepth) toneTimes.RemoveAt(0);

                    var sorted = toneTimes.OrderBy(x => x).ToList();
                    dotLength = sorted[sorted.Count / 2];
                    if (dotLength < MinDotLengthMs) dotLength = MinDotLengthMs;
                }
            }

            symbol.Append(ms < (dotLength * DotDashThresholdMultiplier) ? "." : "-");
            wordSpaceSent = false;
        }

        private void ProcessGap(int ms)
        {
            if (ms < DebounceMs) return;

            if (ms > dotLength * DotDashThresholdMultiplier)
            {
                FlushCharacter();
            }

            if (ms > dotLength * WordGapMultiplier && !wordSpaceSent)
            {
                TextDecoded?.Invoke(this, " ");
                wordSpaceSent = true;
            }
        }

        private void CheckForSilenceTimeout(object state)
        {
            // Runs on a ThreadPool timer thread with no ambient handler: swallow
            // faults so a timer-path error degrades the readout, not the process.
            try
            {
                // A timer callback can fire just after Stop(); no-op so we don't emit a stray space.
                if (!IsRunning) return;

                lock (symbol)
                {
                    if (toneState) return;

                    // Get exact un-interrupted silence duration directly from the clock
                    int currentSilenceMs = (int)stateClock.ElapsedMilliseconds;

                    if (currentSilenceMs > dotLength * DotDashThresholdMultiplier)
                    {
                        FlushCharacter();
                    }

                    if (currentSilenceMs > dotLength * WordGapMultiplier && !wordSpaceSent)
                    {
                        TextDecoded?.Invoke(this, " ");
                        wordSpaceSent = true;
                    }
                }
            }
            catch (Exception ex)
            {
                YAESU_FT_891_Front_End.Log.Warn("CWDecoder.CheckForSilenceTimeout fault: " + ex.Message);
            }
        }

        private void FlushCharacter()
        {
            if (symbol.Length == 0) return;

            string key = symbol.ToString();
            string decodedChar = morse.TryGetValue(key, out string val) ? val : "?";

            symbol.Clear();

            // Fire out event asynchronously to prevent UI blocks from hanging our audio thread
            TextDecoded?.Invoke(this, decodedChar);
        }

        public void Dispose() => Stop();
    }

    public class GoertzelDetector
    {
        private const double BinRounding = 0.5; // Rounds the target frequency to the nearest Goertzel bin index.

        private readonly int sr;
        private readonly int f;

        public GoertzelDetector(int sr, int f) { this.sr = sr; this.f = f; }

        public double Process(float[] samples, int count)
        {
            int n = count;
            if (n == 0) return 0;
            double k = BinRounding + ((n * f) / (double)sr);
            double w = (2 * Math.PI * k) / n;
            double c = 2 * Math.Cos(w);
            double q0 = 0, q1 = 0, q2 = 0;
            for (int i = 0; i < n; i++)
            {
                q0 = c * q1 - q2 + samples[i];
                q2 = q1; q1 = q0;
            }
            double arg = q1 * q1 - q1 * q2 * c + q2 * q2;
            if (arg < 0) arg = 0; // Guard against tiny negative from float rounding -> NaN
            return Math.Sqrt(arg) / n;
        }
    }
}