namespace TodoistRoulette.Core;

/// <summary>
/// Single source of every user-facing UI string, in Russian and English. The active
/// <see cref="Language"/> is set once at startup from the persisted settings and updated when the
/// user switches language in Settings. Mirrors the existing static-helper style of
/// <see cref="RussianFormatting"/> / <c>AppTheme</c>: callers read <c>Strings.X</c> at paint/build
/// time and re-read after the language changes.
/// </summary>
public static class Strings
{
    /// <summary>Active UI language. Defaults to Russian (historical default).</summary>
    public static AppLanguage Language { get; set; } = AppLanguage.Russian;

    private static bool En => Language == AppLanguage.English;

    private static string T(string ru, string en) => En ? en : ru;

    // ---- Formatting that dispatches to the per-language helpers ----

    /// <summary>Humanized due line in the active language.</summary>
    public static string DescribeDue(DateOnly? dueDate, DateOnly today) =>
        En ? EnglishFormatting.DescribeDue(dueDate, today) : RussianFormatting.DescribeDue(dueDate, today);

    /// <summary>Task-count label in the active language.</summary>
    public static string TaskCount(int count) =>
        En ? EnglishFormatting.TaskCount(count) : RussianFormatting.TaskCount(count);

    // ---- Main window ----

    public static string Settings => T("Настройки", "Settings");
    public static string Minimize => T("Свернуть", "Minimize");
    public static string Close => T("Закрыть", "Close");
    public static string AddToken => T("Добавьте токен", "Add a token");
    public static string PreparingList => T("Готовлю список", "Preparing list");
    public static string FindAnotherTask => T("Найти другую задачу", "Pick another task");
    public static string Open => T("Открыть", "Open");
    public static string OpenTask => T("Открыть задачу", "Open task");
    public static string Done => T("Выполнить", "Complete");
    public static string MarkDone => T("Отметить выполненной", "Mark as done");
    public static string Online => T("Онлайн", "Online");
    public static string Offline => T("Офлайн", "Offline");
    public static string TrayClose => T("Закрыть программу", "Exit");
    public static string SyncCache => T("Синхронизировать", "Sync");
    public static string SyncCacheTooltip => T("Синхронизировать с Todoist", "Sync with Todoist");
    public static string Syncing => T("Синхронизация…", "Syncing…");

    // ---- Settings window ----

    public static string CloseSettings => T("Закрыть настройки", "Close settings");
    public static string TokenSection => T("Todoist токен", "Todoist token");
    public static string CheckTokenButton => T("Проверить", "Check");
    public static string CheckTokenAccessible => T("Проверить токен", "Check token");
    public static string ShowOrHideToken => T("Показать или скрыть токен", "Show or hide token");
    public static string HotkeySection => T("Хоткей", "Hotkey");
    public static string ClearHotkey => T("Очистить хоткей", "Clear hotkey");
    public static string ChangeHotkeyButton => T("Изменить", "Change");
    public static string ChangeHotkeyAccessible => T("Изменить хоткей", "Change hotkey");
    public static string SaveButton => T("Сохранить", "Save");
    public static string SaveSettings => T("Сохранить настройки", "Save settings");
    public static string Cancel => T("Отмена", "Cancel");
    public static string LanguageSection => T("Язык", "Language");
    public static string LanguageRussian => "Русский";
    public static string LanguageEnglish => "English";

    // Inline validation / token-check messages
    public static string HotkeyPrompt => T("Задайте хоткей, например Ctrl+Alt+R.", "Set a hotkey, e.g. Ctrl+Alt+R.");
    public static string OpenPageFailed => T("Не удалось открыть страницу Todoist.", "Could not open the Todoist page.");
    public static string EnterTokenToCheck => T("Введите токен для проверки.", "Enter a token to check.");
    public static string CheckUnavailable => T("Проверка недоступна.", "Check is unavailable.");
    public static string CheckingToken => T("Проверяю токен…", "Checking token…");
    public static string TokenValid => T("Токен действителен.", "Token is valid.");
    public static string TokenInvalid => T("Токен недействителен.", "Token is invalid.");
    public static string TodoistUnavailableRetry =>
        T("Todoist недоступен. Попробуйте позже.", "Todoist is unavailable. Try again later.");
}
