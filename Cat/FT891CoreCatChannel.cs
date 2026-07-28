using System;
using System.Threading.Tasks;
using FT891.Core;
using YAESU_FT_891_Front_End;

namespace FT891S_CatControl
{
    /// <summary>
    /// A CAT transport backed by the separate <c>FT891.Core</c> library. All radio
    /// I/O — connection, framing, command pacing, timeout/retry — is handled by
    /// FT891.Core's <see cref="CatSerialEngine"/>. The manager still builds the CAT
    /// frames and interprets replies, so selecting this channel swaps the engine that
    /// moves the bytes without changing the rest of the app.
    /// </summary>
    public sealed class FT891CoreCatChannel : ICatChannel
    {
        private CatSerialEngine _engine;

        public string Name => "FT891.Core library (over serial)";

        public bool IsOpen => _engine != null && _engine.IsConnected;

        public void Open(string comPort)
        {
            Close();
            // 38400 baud matches the radio's CAT RATE and the built-in serial channel.
            _engine = new CatSerialEngine(comPort);
            _engine.Connect();
        }

        public void Close()
        {
            try
            {
                _engine?.Disconnect();
                _engine?.Dispose();
            }
            catch (Exception ex)
            {
                Log.Debug($"FT891.Core channel close failed: {ex.Message}");
            }
            _engine = null;
        }

        public async Task<string> SendFrameAsync(string frame, bool expectReply)
        {
            if (_engine == null || !_engine.IsConnected)
                return null;

            try
            {
                // expectedBytes: -1 auto-detects the reply length for a query;
                // 0 makes a set write-only (no reply is read).
                return await _engine.TransceiveAsync(frame, expectReply ? -1 : 0);
            }
            catch (Exception ex)
            {
                Log.Debug($"FT891.Core send '{frame}' failed: {ex.Message}");
                return null;
            }
        }
    }
}
