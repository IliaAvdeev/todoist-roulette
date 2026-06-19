namespace TodoistRoulette.Core;

/// <summary>
/// Composes native window styles for the borderless main window. A FormBorderStyle.None window does not
/// carry WS_MINIMIZEBOX by default, and Windows will only minimize the foreground window when its taskbar
/// button is clicked if that style is present. We OR it in via CreateParams so the OS can minimize us.
/// </summary>
public static class BorderlessWindowStyle
{
    /// <summary>WS_MINIMIZEBOX.</summary>
    public const int WsMinimizeBox = 0x00020000;

    /// <summary>Returns <paramref name="baseStyle"/> with WS_MINIMIZEBOX set. Idempotent; other bits preserved.</summary>
    public static int EnsureMinimizable(int baseStyle) => baseStyle | WsMinimizeBox;
}
