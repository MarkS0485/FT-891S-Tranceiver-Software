using FT891S_CatControl;
using HamRadioControls;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using static YAESU_FT_891_Front_End.MyStructs;
using static YAESU_FT_891_Front_End.RigStateChanges;

namespace YAESU_FT_891_Front_End
{
    public class FT891S_SerialPort : ICatChannel
    {
        MainWindow mainWindow;

        public SerialPort _port;

        public FT891S_SerialPort(MainWindow mainWindow)
        {
            this.mainWindow = mainWindow;
        }

        // --- ICatChannel ---

        public string Name => "Built-in serial (tutorial engine)";

        public bool IsOpen => _port != null && _port.IsOpen;

        public void Open(string comPort) => OpenPort(comPort);

        public void Close()
        {
            if (_port == null) return;
            try
            {
                _port.DataReceived -= OnDataReceived;
                _port.Close();
                _port.Dispose();
            }
            catch (Exception ex) { Log.Debug($"Serial close failed: {ex.Message}"); }
            _port = null;
        }

        /// <summary>
        /// Writes the frame to the port. Replies are not returned here — they arrive
        /// asynchronously via <see cref="OnDataReceived"/>, which forwards them to the
        /// CAT manager. So this always resolves to <c>null</c>.
        /// </summary>
        public async Task<string> SendFrameAsync(string frame, bool expectReply)
        {
            await SendCAT(frame);
            return null;
        }

        public bool OpenPort(string portName)
        {
            try
            {
                // Release any previously-open port first (reconnect / COM-port change),
                // otherwise the old SerialPort and its DataReceived handler leak.
                if (_port != null)
                {
                    _port.DataReceived -= OnDataReceived;
                    try { _port.Close(); _port.Dispose(); } catch { /* already gone */ }
                    _port = null;
                }

                _port = new SerialPort(portName, 38400, Parity.None, 8, StopBits.One);
                _port.Handshake = Handshake.None;

                _port.DtrEnable = true;
                _port.RtsEnable = true; // optional, not required

                _port.NewLine = ";"; // important for CAT
                _port.DataReceived += OnDataReceived;
                _port.Open();

                mainWindow.ComPortTextBlock.Text = _port.PortName;
                mainWindow.ComPortGreenRectangle.Opacity = _port.IsOpen ? 0.5 : 0.2;

                if (mainWindow.ConsoleDebugLevel == ConsoleDebugLevels.All)
                {
                    Log.Debug("Connected to FT-891");
                }
                return true;
            }
            catch (Exception ex)
            {
                // Open genuinely failed here (e.g. no/invalid port) — this is where the
                // "NONE" state actually applies.
                mainWindow.ComPortTextBlock.Text = "NONE";
                mainWindow.ComPortGreenRectangle.Opacity = 0.2;

                if (mainWindow.ConsoleDebugLevel == ConsoleDebugLevels.All)
                {
                    Log.Debug("ERROR: " + ex.Message);
                }
                return false;
            }
        }

        public async Task SendCAT(string command)
        {
            if (_port == null || !_port.IsOpen)
                return;

            if (!command.EndsWith(";"))
                command += ";";

            _port.Write(command);
            await Task.Delay(5);

            if (mainWindow.ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("SendCAT: " + command);
            }
        }

        private string _buffer = "";
        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                // Read from the port that raised the event, not the instance field: a stale
                // port could otherwise be read after a reconnect reassigned _port.
                var port = sender as SerialPort;
                if (port == null || !port.IsOpen) return;

                _buffer += port.ReadExisting();

                while (_buffer.Contains(";"))
                {
                    int idx = _buffer.IndexOf(";");
                    string frame = _buffer.Substring(0, idx + 1);
                    _buffer = _buffer.Substring(idx + 1);

                    // Guard against shutdown, then marshal to the UI thread with BeginInvoke.
                    // A blocking Invoke here can deadlock with SerialPort.Close(), which waits
                    // for this event thread to drain.
                    var dispatcher = Application.Current?.Dispatcher;
                    if (dispatcher == null) break;

                    dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (mainWindow?._catManager != null)
                            mainWindow._catManager.HandleIncomingData(frame);
                    }));
                }
            }
            catch (Exception serialEx)
            {
                // e.g. the device was abruptly unplugged mid-read.
                System.Diagnostics.Debug.WriteLine($"Serial Port or Buffer Processing Error: {serialEx.Message}");
            }
        }

        public void LoadComPorts()
        {
            // Get available serial ports
            string[] ports = SerialPort.GetPortNames();

            // Feed the array directly to the ItemsControl
            mainWindow.IcComPorts.ItemsSource = ports;
        }

    }
}