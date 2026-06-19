namespace TodoistRoulette.Core;

/// <summary>
/// English counterpart to <see cref="RussianFormatting"/>. Kept separate (rather than folded into
/// the Russian helper) so the frozen Russian formatting tests stay untouched. All date math takes
/// an injected <c>today</c> so the output is deterministic and unit-testable.
/// </summary>
public static class EnglishFormatting
{
    // Fixed English short-month table so output is stable regardless of the host OS locale.
    private static readonly string[] ShortMonths =
    {
        "Jan", "Feb", "Mar", "Apr", "May", "Jun",
        "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
    };

    /// <summary>"&lt;d MMM&gt;" — day number + English short-month abbreviation, e.g. "16 Jun".</summary>
    public static string ShortDate(DateOnly date)
    {
        return $"{date.Day} {ShortMonths[date.Month - 1]}";
    }

    /// <summary>
    /// Humanized due line mirroring <see cref="RussianFormatting.DescribeDue"/> in English.
    /// </summary>
    public static string DescribeDue(DateOnly? dueDate, DateOnly today)
    {
        if (dueDate is null)
        {
            return "No date";
        }

        var due = dueDate.Value;
        var deltaDays = due.DayNumber - today.DayNumber;

        if (deltaDays < 0)
        {
            var overdueBy = -deltaDays;
            return $"Overdue by {overdueBy} {PluralizeDays(overdueBy)} · {ShortDate(due)}";
        }

        if (deltaDays == 0)
        {
            return "Today";
        }

        if (deltaDays == 1)
        {
            return $"Tomorrow · {ShortDate(due)}";
        }

        return ShortDate(due);
    }

    /// <summary>English plural for "day/days".</summary>
    public static string PluralizeDays(int count)
    {
        return Math.Abs(count) == 1 ? "day" : "days";
    }

    /// <summary>English task-count label, e.g. "1 task", "5 tasks".</summary>
    public static string TaskCount(int count)
    {
        return $"{count} {(Math.Abs(count) == 1 ? "task" : "tasks")}";
    }
}
