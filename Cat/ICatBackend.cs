using System.Threading.Tasks;

namespace FT891S_CatControl
{
    /// <summary>
    /// The seam the UI talks to for radio control. This abstracts *how* CAT commands
    /// reach the rig, so the front end depends on this interface rather than on any one
    /// concrete engine.
    /// <para>
    /// The tutorial engine (<see cref="FT891S_CatManager"/>) is the default
    /// implementation. Alternative backends — for example an adapter over the separate
    /// FT891.Core library — plug in beneath this via an <see cref="ICatChannel"/>
    /// selected in <see cref="CatChannelRegistry"/>, without the rest of the app changing.
    /// </para>
    /// </summary>
    public interface ICatBackend
    {
        /// <summary>Human-readable name shown in the backend selector.</summary>
        string Name { get; }

        /// <summary>The shared model of the radio's current state.</summary>
        RadioState State { get; }

        /// <summary>Delay (ms) between iterations of the outgoing poll loop.</summary>
        int OutGoingDataLoopDelay { get; set; }

        /// <summary>True while the outgoing poll loop is running.</summary>
        bool OutGoingDataLoop_IsRunning { get; set; }

        /// <summary>Send a CAT command built from a raw parameter string.</summary>
        Task SendCatCommandAsync(string opCode, string manualParameters, int delayMs = 0);

        /// <summary>Send (or query with) a bare CAT opcode.</summary>
        Task SendCatCommandAsync(string opCode, int delayMs = 0);

        /// <summary>Send a CAT command built from typed parameter values.</summary>
        Task SendCatCommandAsync(string opCode, object[] values, int delayMs = 0);

        /// <summary>Send a raw, already-formatted CAT frame through the active channel.</summary>
        Task SendRawAsync(string frame);

        /// <summary>Open the active transport channel on the given COM port.</summary>
        void Connect(string comPort);

        /// <summary>Close the active transport channel.</summary>
        void Disconnect();

        /// <summary>Parse one CAT reply line and apply it to <see cref="State"/>.</summary>
        void HandleIncomingData(string serialMessageLine);

        /// <summary>Start the background loop that polls the rig for state.</summary>
        void StartOutgoingDataLoop();

        /// <summary>Stop the background poll loop.</summary>
        void StopOutgoingDataLoop();
    }
}
