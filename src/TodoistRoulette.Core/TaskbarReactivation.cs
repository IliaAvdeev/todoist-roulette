namespace TodoistRoulette.Core;

public enum ReactivationAction
{
    Surface,
    Minimize
}

/// <summary>
/// Decides how the already-running instance should react to a "show existing instance" request
/// (e.g. a click on the pinned taskbar button, which relaunches the exe under single-instance).
/// If the window is already up front for the user, the click is a toggle-to-hide; otherwise surface it.
/// </summary>
public static class TaskbarReactivation
{
    public static ReactivationAction Decide(bool isVisible, bool isMinimized, bool isForeground)
        => isVisible && !isMinimized && isForeground
            ? ReactivationAction.Minimize
            : ReactivationAction.Surface;
}
