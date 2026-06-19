namespace TodoistRoulette.Core;

/// <summary>
/// The left urgency stripe color family for the main card (spec AC1). The WinForms layer maps
/// each kind to a concrete themed color; the decision itself is pure and unit-testable.
/// </summary>
public enum StripeKind
{
    /// <summary>No task / empty state — no colored stripe.</summary>
    None,

    /// <summary>Overdue task — red stripe.</summary>
    Overdue,

    /// <summary>Non-overdue P1 — theme accent (purple) stripe.</summary>
    Accent
}

/// <summary>
/// Pure decision helpers backing the swappable theme and the urgency stripe.
/// </summary>
public static class AppThemeRules
{
    /// <summary>
    /// Frozen stripe rule (spec AC1):
    /// no task → None; overdue → Overdue (red); else accent (purple), with P1 emphasized.
    /// </summary>
    public static StripeKind StripeFor(bool hasTask, bool isOverdue)
    {
        if (!hasTask)
        {
            return StripeKind.None;
        }

        if (isOverdue)
        {
            return StripeKind.Overdue;
        }

        return StripeKind.Accent;
    }

    /// <summary>
    /// Maps the Windows <c>AppsUseLightTheme</c> registry value to an "is light" decision.
    /// The value is 1 for light, 0 for dark; a missing/unknown value defaults to light.
    /// </summary>
    public static bool IsLightThemeFromRegistry(int? appsUseLightTheme)
    {
        // 0 explicitly means dark; anything else (1, missing, unexpected) is treated as light.
        return appsUseLightTheme != 0;
    }
}
