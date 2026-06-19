namespace TodoistRoulette.Core;

/// <summary>
/// Pure, OS-locale-independent Russian formatting helpers used by the UI.
/// All date math takes an injected <c>today</c> so the output is deterministic and unit-testable.
/// </summary>
public static class RussianFormatting
{
    // Fixed Russian short-month table (genitive-style abbreviations as used by Russian UIs),
    // so output is stable regardless of the host OS locale / CultureInfo availability.
    private static readonly string[] ShortMonths =
    {
        "янв.", "февр.", "март", "апр.", "мая", "июн.",
        "июл.", "авг.", "сент.", "окт.", "нояб.", "дек."
    };

    /// <summary>
    /// "<d MMM>" — day number + Russian short-month abbreviation, e.g. "16 июн.".
    /// </summary>
    public static string ShortDate(DateOnly date)
    {
        return $"{date.Day} {ShortMonths[date.Month - 1]}";
    }

    /// <summary>
    /// Humanized due line: relative phrase + localized absolute date.
    /// See spec AC3 for the frozen rules.
    /// </summary>
    public static string DescribeDue(DateOnly? dueDate, DateOnly today)
    {
        if (dueDate is null)
        {
            return "Без даты";
        }

        var due = dueDate.Value;
        var deltaDays = due.DayNumber - today.DayNumber;

        if (deltaDays < 0)
        {
            var overdueBy = -deltaDays;
            return $"Просрочено {overdueBy} {PluralizeDays(overdueBy)} · {ShortDate(due)}";
        }

        if (deltaDays == 0)
        {
            return "Сегодня";
        }

        if (deltaDays == 1)
        {
            return $"Завтра · {ShortDate(due)}";
        }

        return ShortDate(due);
    }

    /// <summary>
    /// Russian plural form for "день/дня/дней" given a non-negative day count.
    /// </summary>
    public static string PluralizeDays(int count)
    {
        return Pluralize(count, "день", "дня", "дней");
    }

    /// <summary>
    /// Russian task-count label, e.g. "1 задача", "4 задачи", "5 задач".
    /// </summary>
    public static string TaskCount(int count)
    {
        return $"{count} {Pluralize(count, "задача", "задачи", "задач")}";
    }

    /// <summary>
    /// Selects the correct Russian plural form (one / few / many) for <paramref name="count"/>.
    /// </summary>
    public static string Pluralize(int count, string one, string few, string many)
    {
        var n = Math.Abs(count);
        var mod100 = n % 100;
        if (mod100 is >= 11 and <= 14)
        {
            return many;
        }

        return (n % 10) switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many
        };
    }
}
