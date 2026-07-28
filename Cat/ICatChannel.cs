using System.Threading.Tasks;

namespace FT891S_CatControl
{
    /// <summary>
    /// A swappable transport that moves CAT frames to and from the radio. This is the
    /// point where the user chooses the engine: the built-in serial channel, or an
    /// adapter over the FT891.Core library. <see cref="FT891S_CatManager"/> builds the
    /// CAT frames and interprets replies; the channel only carries bytes.
    /// </summary>
    public interface ICatChannel
    {
        /// <summary>Human-readable name shown in the engine selector.</summary>
        string Name { get; }

        /// <summary>True while the channel is connected and usable.</summary>
        bool IsOpen { get; }

        /// <summary>Open the channel on the given COM port.</summary>
        void Open(string comPort);

        /// <summary>Close the channel. Safe to call when already closed.</summary>
        void Close();

        /// <summary>
        /// Send one CAT frame (e.g. <c>"FA014250000;"</c>).
        /// <para>
        /// When <paramref name="expectReply"/> is true the frame is a query and the
        /// method returns the radio's reply frame. When false it is a write-only set
        /// and the method returns <c>null</c> or empty.
        /// </para>
        /// <para>
        /// A channel whose replies arrive asynchronously (the serial channel raises
        /// them through the app's existing data-received path) always returns
        /// <c>null</c>; a request/response channel (FT891.Core) returns the reply so
        /// the manager can parse it inline.
        /// </para>
        /// </summary>
        Task<string> SendFrameAsync(string frame, bool expectReply);
    }
}
