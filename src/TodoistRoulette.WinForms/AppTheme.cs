using System.Drawing.Drawing2D;
using TodoistRoulette.Core;

namespace TodoistRoulette.WinForms;

/// <summary>
/// A complete color set for one theme variant (Light or Dark). Every owner-drawn control reads
/// colors through <see cref="AppTheme"/>, which forwards to the <see cref="AppTheme.Current"/>
/// palette, so swapping the palette at runtime and repainting flips the whole app's look.
/// </summary>
internal sealed class ThemePalette
{
    public required Color Canvas { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceHover { get; init; }
    public required Color SurfacePressed { get; init; }
    public required Color Border { get; init; }
    public required Color BorderStrong { get; init; }
    public required Color TextPrimary { get; init; }
    public required Color TextSecondary { get; init; }
    public required Color TextMuted { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentEnd { get; init; }
    public required Color AccentHover { get; init; }
    public required Color AccentHoverEnd { get; init; }
    public required Color AccentPressed { get; init; }
    public required Color AccentPressedEnd { get; init; }
    public required Color Focus { get; init; }
    public required Color Success { get; init; }
    public required Color SuccessSurface { get; init; }
    public required Color OverdueText { get; init; }
    public required Color OverdueSurface { get; init; }
    public required Color NeutralBadgeSurface { get; init; }
    public required Color DisabledSurface { get; init; }
    public required Color CardShadow { get; init; }
    public required Color LavenderSurface { get; init; }
    public required Color LavenderSurfaceLight { get; init; }
    public required Color WindowButtonDangerHover { get; init; }

    // Priority pill colors (spec Section 4). P1 = purple, red reserved for overdue only.
    public required Color P1PillSurface { get; init; }
    public required Color P1PillText { get; init; }
    public required Color P2PillSurface { get; init; }
    public required Color P2PillText { get; init; }
    public required Color P3PillSurface { get; init; }
    public required Color P3PillText { get; init; }
    public required Color P4PillSurface { get; init; }
    public required Color P4PillText { get; init; }
}

internal static class AppTheme
{
    public const int Space1 = 8;
    public const int Space2 = 16;
    public const int Space3 = 24;
    public const int Space4 = 32;
    public const int RadiusSmall = 10;
    public const int RadiusMedium = 10;
    public const int RadiusLarge = 12;
    public const int RadiusWindow = 16;
    public const int RadiusPill = 999;
    public const int ReferenceWindowWidth = 420;
    public const int ReferenceWindowHeight = 256;
    public const int WindowPadding = 16;
    public const int TopBarHeight = 32;
    public const int MinimumCardHeight = 112;
    public const int ReferenceButtonHeight = 36;
    public const int ButtonContentPadding = 6;
    public const int ReferenceIconSize = 16;
    public const int ReferenceTitleIconSize = 24;
    public const int ReferenceStatusIconSize = 12;
    public const int ReferenceStatusDotSize = 8;
    public const int StripeWidth = 4;
    public const int SettingsDialogWidth = 360;
    // Height grew to fit the language section + switcher below the hotkey section.
    public const int SettingsDialogHeight = 352;
    public const int SettingsDialogPadding = 12;
    public const int SettingsDialogFieldHeight = 32;
    public const int SettingsDialogButtonHeight = 34;
    public const int SettingsDialogIconSize = 24;

    private static readonly ThemePalette LightPalette = new()
    {
        Canvas = Color.FromArgb(243, 246, 251),
        Surface = Color.White,
        SurfaceHover = Color.FromArgb(248, 250, 252),
        SurfacePressed = Color.FromArgb(238, 242, 247),
        Border = Color.FromArgb(216, 222, 232),
        BorderStrong = Color.FromArgb(183, 193, 209),
        TextPrimary = Color.FromArgb(17, 24, 39),
        TextSecondary = Color.FromArgb(107, 114, 128),
        TextMuted = Color.FromArgb(119, 132, 156),
        Accent = Color.FromArgb(103, 80, 245),
        // A real two-tone accent gradient (start indigo -> end violet) per AC10.
        AccentEnd = Color.FromArgb(139, 92, 246),
        AccentHover = Color.FromArgb(116, 95, 247),
        AccentHoverEnd = Color.FromArgb(151, 105, 248),
        AccentPressed = Color.FromArgb(86, 64, 218),
        AccentPressedEnd = Color.FromArgb(120, 78, 224),
        Focus = Color.FromArgb(76, 110, 245),
        Success = Color.FromArgb(16, 185, 129),
        SuccessSurface = Color.FromArgb(231, 247, 239),
        OverdueText = Color.FromArgb(220, 38, 38),
        OverdueSurface = Color.FromArgb(254, 242, 242),
        NeutralBadgeSurface = Color.FromArgb(239, 243, 250),
        DisabledSurface = Color.FromArgb(232, 237, 245),
        CardShadow = Color.FromArgb(15, 17, 24, 39),
        LavenderSurface = Color.FromArgb(241, 239, 255),
        LavenderSurfaceLight = Color.FromArgb(248, 247, 255),
        WindowButtonDangerHover = Color.FromArgb(232, 17, 35),
        P1PillSurface = Color.FromArgb(241, 239, 255),
        P1PillText = Color.FromArgb(103, 80, 245),
        P2PillSurface = Color.FromArgb(254, 243, 230),
        P2PillText = Color.FromArgb(180, 83, 9),
        P3PillSurface = Color.FromArgb(232, 240, 254),
        P3PillText = Color.FromArgb(29, 78, 216),
        P4PillSurface = Color.FromArgb(239, 243, 250),
        P4PillText = Color.FromArgb(107, 114, 128)
    };

    private static readonly ThemePalette DarkPalette = new()
    {
        Canvas = Color.FromArgb(18, 20, 27),
        Surface = Color.FromArgb(30, 33, 43),
        SurfaceHover = Color.FromArgb(40, 44, 56),
        SurfacePressed = Color.FromArgb(48, 53, 66),
        Border = Color.FromArgb(54, 59, 74),
        BorderStrong = Color.FromArgb(78, 85, 104),
        TextPrimary = Color.FromArgb(237, 240, 247),
        TextSecondary = Color.FromArgb(159, 168, 184),
        TextMuted = Color.FromArgb(122, 131, 148),
        Accent = Color.FromArgb(139, 119, 250),
        AccentEnd = Color.FromArgb(167, 130, 250),
        AccentHover = Color.FromArgb(152, 133, 251),
        AccentHoverEnd = Color.FromArgb(178, 144, 251),
        AccentPressed = Color.FromArgb(120, 98, 235),
        AccentPressedEnd = Color.FromArgb(150, 110, 238),
        Focus = Color.FromArgb(130, 158, 255),
        Success = Color.FromArgb(52, 211, 153),
        SuccessSurface = Color.FromArgb(24, 56, 47),
        OverdueText = Color.FromArgb(248, 113, 113),
        OverdueSurface = Color.FromArgb(58, 30, 33),
        NeutralBadgeSurface = Color.FromArgb(45, 50, 62),
        DisabledSurface = Color.FromArgb(40, 44, 56),
        CardShadow = Color.FromArgb(80, 0, 0, 0),
        LavenderSurface = Color.FromArgb(46, 42, 74),
        LavenderSurfaceLight = Color.FromArgb(40, 38, 60),
        WindowButtonDangerHover = Color.FromArgb(232, 17, 35),
        P1PillSurface = Color.FromArgb(46, 42, 74),
        P1PillText = Color.FromArgb(178, 162, 252),
        P2PillSurface = Color.FromArgb(64, 47, 24),
        P2PillText = Color.FromArgb(245, 180, 110),
        P3PillSurface = Color.FromArgb(28, 44, 72),
        P3PillText = Color.FromArgb(130, 170, 250),
        P4PillSurface = Color.FromArgb(45, 50, 62),
        P4PillText = Color.FromArgb(159, 168, 184)
    };

    private static ThemePalette _current = LightPalette;

    /// <summary>Raised when the active theme changes so owner-drawn controls can repaint.</summary>
    public static event EventHandler? ThemeChanged;

    public static bool IsLight { get; private set; } = true;

    public static ThemePalette Current => _current;

    /// <summary>
    /// Switches the active palette. Returns true if the theme actually changed (callers can skip
    /// a repaint otherwise). Always raises <see cref="ThemeChanged"/> when it changes.
    /// </summary>
    public static bool SetTheme(bool isLight)
    {
        if (IsLight == isLight)
        {
            return false;
        }

        IsLight = isLight;
        _current = isLight ? LightPalette : DarkPalette;
        ThemeChanged?.Invoke(null, EventArgs.Empty);
        return true;
    }

    public static Color Canvas => _current.Canvas;
    public static Color Surface => _current.Surface;
    public static Color SurfaceHover => _current.SurfaceHover;
    public static Color SurfacePressed => _current.SurfacePressed;
    public static Color Border => _current.Border;
    public static Color BorderStrong => _current.BorderStrong;
    public static Color TextPrimary => _current.TextPrimary;
    public static Color TextSecondary => _current.TextSecondary;
    public static Color TextMuted => _current.TextMuted;
    public static Color Accent => _current.Accent;
    public static Color AccentEnd => _current.AccentEnd;
    public static Color AccentHover => _current.AccentHover;
    public static Color AccentHoverEnd => _current.AccentHoverEnd;
    public static Color AccentPressed => _current.AccentPressed;
    public static Color AccentPressedEnd => _current.AccentPressedEnd;
    public static Color Focus => _current.Focus;
    public static Color Success => _current.Success;
    public static Color SuccessSurface => _current.SuccessSurface;
    public static Color OverdueText => _current.OverdueText;
    public static Color OverdueSurface => _current.OverdueSurface;
    public static Color NeutralBadgeSurface => _current.NeutralBadgeSurface;
    public static Color DisabledSurface => _current.DisabledSurface;
    public static Color CardShadow => _current.CardShadow;
    public static Color LavenderSurface => _current.LavenderSurface;
    public static Color LavenderSurfaceLight => _current.LavenderSurfaceLight;
    public static Color WindowButtonDangerHover => _current.WindowButtonDangerHover;

    /// <summary>Pill (surface, text) colors for a task priority (spec Section 4).</summary>
    public static (Color Surface, Color Text) PillFor(TodoistPriority priority)
    {
        return priority switch
        {
            TodoistPriority.P1 => (_current.P1PillSurface, _current.P1PillText),
            TodoistPriority.P2 => (_current.P2PillSurface, _current.P2PillText),
            TodoistPriority.P3 => (_current.P3PillSurface, _current.P3PillText),
            _ => (_current.P4PillSurface, _current.P4PillText)
        };
    }

    /// <summary>Concrete stripe color for a <see cref="StripeKind"/> in the current theme.</summary>
    public static Color StripeColor(StripeKind kind)
    {
        return kind switch
        {
            StripeKind.Overdue => _current.OverdueText,
            StripeKind.Accent => _current.Accent,
            _ => Color.Transparent
        };
    }

    public static readonly Font BodyFont = new("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font TitleFont = new("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font SecondaryTextFont = new("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font TaskTitleFont = new("Segoe UI Semibold", 13.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font ButtonFont = new("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font SecondaryButtonFont = new("Segoe UI Medium", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BadgeFont = new("Segoe UI Medium", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font PillFont = new("Segoe UI Semibold", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font MetaFont = new("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DialogTitleFont = new("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DialogLeadFont = new("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DialogSectionFont = new("Segoe UI Semibold", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DialogFieldFont = new("Segoe UI", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DialogHelpFont = new("Segoe UI", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font IconFont = new("Segoe MDL2 Assets", 12F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BadgeIconFont = new("Segoe MDL2 Assets", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font MetaIconFont = new("Segoe MDL2 Assets", 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font AccentIconFont = new("Segoe UI Symbol", 12F, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font LargeIconFont = new("Segoe MDL2 Assets", 36F, FontStyle.Regular, GraphicsUnit.Point);

    public static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return path;
        }

        radius = Math.Max(0, radius);
        var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            path.CloseFigure();
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

}
