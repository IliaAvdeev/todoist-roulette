namespace TodoistRoulette.Core;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008
}

public sealed record HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKeyCode, string KeyName)
{
    public static HotkeyGesture Default { get; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'R', "R");

    public static IReadOnlyList<HotkeyGesture> DefaultCandidates { get; } =
    [
        Default,
        new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'T', "T"),
        new(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 'R', "R"),
        new(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 'T', "T"),
        new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 'R', "R"),
        new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 'T', "T")
    ];

    public static bool IsDefaultCandidate(HotkeyGesture gesture)
    {
        return DefaultCandidates.Contains(gesture);
    }

    public static bool TryParse(string? value, out HotkeyGesture gesture)
    {
        gesture = Default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        HotkeyModifiers modifiers = HotkeyModifiers.None;
        int? virtualKey = null;
        string? keyName = null;

        foreach (var part in parts)
        {
            if (TryReadModifier(part, out var modifier))
            {
                modifiers |= modifier;
                continue;
            }

            if (virtualKey is not null || !TryReadKey(part, out var keyCode, out var normalizedKeyName))
            {
                return false;
            }

            virtualKey = keyCode;
            keyName = normalizedKeyName;
        }

        if (modifiers == HotkeyModifiers.None || virtualKey is null || keyName is null)
        {
            return false;
        }

        gesture = new HotkeyGesture(modifiers, virtualKey.Value, keyName);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(KeyName);
        return string.Join("+", parts);
    }

    private static bool TryReadModifier(string part, out HotkeyModifiers modifier)
    {
        modifier = HotkeyModifiers.None;
        switch (part.Trim().ToUpperInvariant())
        {
            case "CTRL":
            case "CONTROL":
            case "КОНТРОЛ":
            case "КОНТРОЛЬ":
                modifier = HotkeyModifiers.Control;
                return true;
            case "ALT":
                modifier = HotkeyModifiers.Alt;
                return true;
            case "SHIFT":
                modifier = HotkeyModifiers.Shift;
                return true;
            case "WIN":
            case "WINDOWS":
            case "META":
                modifier = HotkeyModifiers.Windows;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadKey(string part, out int virtualKeyCode, out string keyName)
    {
        virtualKeyCode = 0;
        keyName = string.Empty;
        var key = part.Trim();

        if (key.Length == 1)
        {
            var c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                virtualKeyCode = c;
                keyName = c.ToString();
                return true;
            }
        }

        var upper = key.ToUpperInvariant();
        if (upper.StartsWith('F') && int.TryParse(upper[1..], out var functionKey) && functionKey is >= 1 and <= 24)
        {
            virtualKeyCode = 0x70 + functionKey - 1;
            keyName = $"F{functionKey}";
            return true;
        }

        if (KnownKeys.TryGetValue(upper, out var known))
        {
            virtualKeyCode = known.VirtualKeyCode;
            keyName = known.DisplayName;
            return true;
        }

        return false;
    }

    private static readonly IReadOnlyDictionary<string, (int VirtualKeyCode, string DisplayName)> KnownKeys =
        new Dictionary<string, (int VirtualKeyCode, string DisplayName)>(StringComparer.OrdinalIgnoreCase)
        {
            ["SPACE"] = (0x20, "Space"),
            ["ПРОБЕЛ"] = (0x20, "Space"),
            ["ENTER"] = (0x0D, "Enter"),
            ["RETURN"] = (0x0D, "Enter"),
            ["ESC"] = (0x1B, "Esc"),
            ["ESCAPE"] = (0x1B, "Esc"),
            ["TAB"] = (0x09, "Tab"),
            ["DELETE"] = (0x2E, "Delete"),
            ["DEL"] = (0x2E, "Delete"),
            ["INSERT"] = (0x2D, "Insert"),
            ["INS"] = (0x2D, "Insert"),
            ["HOME"] = (0x24, "Home"),
            ["END"] = (0x23, "End"),
            ["PAGEUP"] = (0x21, "PageUp"),
            ["PAGEDOWN"] = (0x22, "PageDown"),
            ["LEFT"] = (0x25, "Left"),
            ["UP"] = (0x26, "Up"),
            ["RIGHT"] = (0x27, "Right"),
            ["DOWN"] = (0x28, "Down")
        };
}
