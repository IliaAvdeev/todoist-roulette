using System.Runtime.InteropServices;

namespace TodoistRoulette.WinForms;

/// <summary>
/// Shared identifiers and Win32 plumbing that let a freshly launched (non-primary) process ask the already
/// running instance to surface itself. The window message is registered from a stable string so both processes
/// resolve the same message id.
/// </summary>
internal static class SingleInstanceMessaging
{
    // Stable, app-specific identity. Local\ scopes the mutex to the current Windows session / user.
    private const string Identity = "TodoistRoulette.SingleInstance.7b1e2f9c-4a3d-4c6e-9f21-8d5a3c2b1e40";

    private const int HwndBroadcast = 0xFFFF;

    /// <summary>Named mutex identity used by <see cref="TodoistRoulette.Core.SingleInstanceGate"/>.</summary>
    public static readonly string MutexName = "Local\\" + Identity;

    /// <summary>
    /// Registered window message broadcast by a second launch and handled by the primary instance.
    /// Registered message ids are identical across processes for the same string.
    /// </summary>
    public static readonly int ShowExistingInstanceMessage = RegisterWindowMessage(Identity + ".Show");

    /// <summary>
    /// Broadcasts the "show yourself" message to all top-level windows. The primary instance (even when hidden
    /// to the tray) receives it and restores its window.
    /// </summary>
    public static void NotifyExistingInstance()
    {
        if (ShowExistingInstanceMessage == 0)
        {
            return;
        }

        PostMessage((IntPtr)HwndBroadcast, ShowExistingInstanceMessage, IntPtr.Zero, IntPtr.Zero);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int RegisterWindowMessage(string lpString);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
