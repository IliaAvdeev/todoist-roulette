namespace TodoistRoulette.Core;

public static class DefaultHotkeySelector
{
    public static HotkeyGesture? PickFirstAvailable(Func<HotkeyGesture, bool> isAvailable)
    {
        ArgumentNullException.ThrowIfNull(isAvailable);

        foreach (var candidate in HotkeyGesture.DefaultCandidates)
        {
            if (isAvailable(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    public static HotkeyGesture? PickFallbackForFailedHotkey(HotkeyGesture requested, Func<HotkeyGesture, bool> isAvailable)
    {
        return HotkeyGesture.IsDefaultCandidate(requested)
            ? PickFirstAvailable(isAvailable)
            : null;
    }
}
