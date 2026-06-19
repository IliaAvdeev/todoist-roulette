using System.Runtime.InteropServices;
using TodoistRoulette.Core;

namespace TodoistRoulette.WinForms;

internal static class Program
{
    private const string AppUserModelId = "TodoistRoulette.App";

    [STAThread]
    private static void Main()
    {
        // Bind the running window to the pinned taskbar button so a click reaches the existing instance
        // (single-instance toggle) instead of always spawning the "surface" relaunch path.
        try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); } catch { /* non-fatal */ }

        using var instanceGate = new SingleInstanceGate(SingleInstanceMessaging.MutexName);
        if (!instanceGate.TryAcquire())
        {
            // Another instance is already running: ask it to surface itself, then exit without a second window.
            SingleInstanceMessaging.NotifyExistingInstance();
            return;
        }

        ApplicationConfiguration.Initialize();

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        var settingsStore = new SettingsStore(new WindowsDpapiSecretProtector());
        var todoistClient = new TodoistRestClient(httpClient);
        var startupRegistration = new StartupRegistration(new WindowsStartupCommandStore());
        Application.Run(new MainForm(settingsStore, todoistClient, new TaskSelector(), startupRegistration));
    }

    [DllImport("shell32.dll", PreserveSig = false)]
    private static extern void SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string appID);
}
