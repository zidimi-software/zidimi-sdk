using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Zidimi.Gallery.WinForms;

internal static class Program
{
    // DPI Awareness for crisp rendering on high-DPI displays
    private const int PROCESS_PER_MONITOR_DPI_AWARE = 2;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiAwarenessContext);

    [DllImport("shcore.dll", SetLastError = true)]
    private static extern int SetProcessDpiAwareness(int awareness);

    [STAThread]
    private static void Main()
    {
        // Enable per-monitor DPI awareness (Win10 1703+)
        try
        {
            if (Environment.OSVersion.Version >= new Version(10, 0, 15063))
            {
                SetProcessDpiAwareness(PROCESS_PER_MONITOR_DPI_AWARE);
            }
        }
        catch { /* Ignore DPI errors */ }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#if NET48
        // HighDpiMode not available in .NET Framework 4.8
#else
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        Application.Run(new MainForm());
    }
}