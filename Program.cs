using System;
using System.Threading;
using System.Windows.Forms;

namespace Caffeine
{
    internal static class Program
    {
        // Named mutex used to guarantee only one instance runs per user session.
        // "Global\" would make it per-machine; per-user (default) is what we want here.
        private const string MutexName = "Caffeine_ForWindows_SingleInstance_Mutex";

        [STAThread]
        private static void Main()
        {
            using var mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show(
                    "Caffeine is already running. Look for the coffee cup icon in the system tray.",
                    "Caffeine",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (_, e) =>
                MessageBox.Show(e.Exception.ToString(), "Caffeine - Unexpected Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            // ApplicationContext with no main form -> no taskbar button, tray-only app.
            Application.Run(new TrayAppContext());

            // Mutex is released here (end of using-block) when the app exits.
            GC.KeepAlive(mutex);
        }
    }
}
