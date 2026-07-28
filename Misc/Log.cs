using System.Diagnostics;

namespace YAESU_FT_891_Front_End
{
    /// <summary>
    /// Minimal diagnostics sink for the app. This is a WPF <c>WinExe</c> with no
    /// console attached, so the original <c>Console.WriteLine</c> debug output went
    /// nowhere useful. Routing through <see cref="Debug"/>/<see cref="Trace"/> makes
    /// it visible in the debugger/Output window and strips cleanly from Release builds.
    /// </summary>
    public static class Log
    {
        /// <summary>Diagnostic message; compiled out of Release builds.</summary>
        [Conditional("DEBUG")]
        public static void Debug(object message) => Trace.WriteLine(message);

        /// <summary>Diagnostic message; compiled out of Release builds.</summary>
        [Conditional("DEBUG")]
        public static void Debug(string format, params object[] args) =>
            Trace.WriteLine(args == null || args.Length == 0 ? format : string.Format(format, args));

        /// <summary>Warning kept in all builds (recoverable faults worth surfacing).</summary>
        public static void Warn(object message) => Trace.TraceWarning("{0}", message);

        /// <summary>Error kept in all builds.</summary>
        public static void Error(object message) => Trace.TraceError("{0}", message);
    }
}
