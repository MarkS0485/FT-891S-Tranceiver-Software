using System;
using System.Collections.Generic;
using System.Windows;
using static YAESU_FT_891_Front_End.MainWindow;

namespace YAESU_FT_891_Front_End
{
    public class PacketManagement
    {
        private readonly MainWindow mainWindow;

        private DateTime lastSendFlashTime = DateTime.MinValue;
        private DateTime lastReceiveFlashTime = DateTime.MinValue;

        private long currentFPS;

        private double currentSendFrameCount;
        private double currentReceiveFrameCount;

        public string currentSendCATCommand = string.Empty;

        // Bounded set of sent-but-not-yet-matched 2-char opcodes. A single
        // currentSendCATCommand is overwritten on every send, so matching a reply
        // against only the last-sent command under-reports PDR when commands are
        // pipelined. Instead we enqueue each sent opcode and match+remove on receive.
        private readonly object _sentOpcodesLock = new object();
        private readonly List<string> _outstandingSentOpcodes = new List<string>();
        private const int MaxOutstandingSentOpcodes = 64;

        public PacketManagement(MainWindow mainWindow)
        {
            this.mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));
        }

        public void UpdateSendFPS()
        {
            currentFPS++;
            currentSendFrameCount++;

            // Record the opcode we just sent so a later reply can be matched to it.
            // UpdateSendFPS is called immediately after currentSendCATCommand is
            // assigned at every send site, so this is the natural enqueue point.
            EnqueueSentOpcode(currentSendCATCommand);

            // Cosmetic FPS/LED/PDR update only — must never block the (possibly
            // thread-pool) poll thread, so post asynchronously via BeginInvoke.
            // Explicitly cast to (Action) to satisfy the .NET 4.8 compiler
            mainWindow.Dispatcher.BeginInvoke((Action)(() =>
            {
                DateTime now = DateTime.Now;

                if (now > lastSendFlashTime + TimeSpan.FromSeconds(1))
                {
                    mainWindow.FPSTextBlock.Text = currentFPS.ToString();
                    currentFPS = 0;

                    mainWindow.SwitchSendRedLEDRectangle(true);

                    lastSendFlashTime = now;
                }
                else if (now > lastSendFlashTime + TimeSpan.FromMilliseconds(200))
                {
                    mainWindow.SwitchSendRedLEDRectangle(false);
                }

                UpdatePDR();
            }));
        }

        public void UpdateReceiveFPS(string incomingMessage)
        {
            // Match this reply's opcode against an outstanding sent opcode and
            // remove it, so every distinct reply counts toward PDR (not just the
            // last-sent command).
            if (TryMatchReceivedOpcode(incomingMessage))
            {
                currentReceiveFrameCount++;
            }

            // Cosmetic FPS/LED/PDR update only — must never block the (possibly
            // thread-pool) poll thread, so post asynchronously via BeginInvoke.
            // Explicitly cast to (Action) to satisfy the .NET 4.8 compiler
            mainWindow.Dispatcher.BeginInvoke((Action)(() =>
            {
                DateTime now = DateTime.Now;

                if (now > lastReceiveFlashTime + TimeSpan.FromSeconds(1))
                {
                    mainWindow.ReceiveGreenLEDRectangle.Opacity = 0.5;
                    lastReceiveFlashTime = now;
                }
                else if (now > lastReceiveFlashTime + TimeSpan.FromMilliseconds(200))
                {
                    mainWindow.ReceiveGreenLEDRectangle.Opacity = 0.2;
                }

                UpdatePDR();
            }));
        }

        public void UpdatePDR()
        {
            double finalPdr = CalculatePDR(currentSendFrameCount, currentReceiveFrameCount);
            mainWindow.PDRTextBlock.Text = finalPdr.ToString("F0") + "%";
        }

        // Enqueue the 2-char opcode of a command we just sent. Bounded FIFO: when
        // the cap is exceeded the oldest outstanding opcode is dropped so an
        // unanswered command can never grow the set without limit.
        private void EnqueueSentOpcode(string sentCommand)
        {
            if (string.IsNullOrEmpty(sentCommand) || sentCommand.Length < 2)
            {
                return;
            }

            string opcode = sentCommand.Substring(0, 2);

            lock (_sentOpcodesLock)
            {
                _outstandingSentOpcodes.Add(opcode);

                while (_outstandingSentOpcodes.Count > MaxOutstandingSentOpcodes)
                {
                    _outstandingSentOpcodes.RemoveAt(0); // drop oldest
                }
            }
        }

        // Match an incoming reply's 2-char opcode against an outstanding sent
        // opcode, removing the first match. Returns true when a matching command
        // was outstanding (i.e. this reply corresponds to something we sent).
        private bool TryMatchReceivedOpcode(string received)
        {
            if (string.IsNullOrEmpty(received) || received.Length < 2)
            {
                return false;
            }

            string opcode = received.Substring(0, 2);

            lock (_sentOpcodesLock)
            {
                for (int i = 0; i < _outstandingSentOpcodes.Count; i++)
                {
                    if (_outstandingSentOpcodes[i].Equals(opcode, StringComparison.OrdinalIgnoreCase))
                    {
                        _outstandingSentOpcodes.RemoveAt(i);
                        return true;
                    }
                }
            }

            return false;
        }

        private double CalculatePDR(double sent, double received)
        {
            if (sent <= 0.0)
            {
                return 100.0;
            }

            double result = (received / sent) * 100.0;

            if (result > 100.0) return 100.0;
            if (result < 0.0) return 0.0;

            return result;
        }
    }
}