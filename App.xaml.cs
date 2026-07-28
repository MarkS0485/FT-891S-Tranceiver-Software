using System.Windows;
using System.Windows.Threading;

namespace YAESU_FT_891_Front_End
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            // Last-resort handler: log an otherwise-fatal UI-thread exception and keep the
            // app alive so the window's Closing cleanup (save state, release the port) can
            // still run, rather than the process dying abruptly with the radio port held.
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Error($"Unhandled UI exception: {e.Exception}");
            e.Handled = true;
        }
    }
}
