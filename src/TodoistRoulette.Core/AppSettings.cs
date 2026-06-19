using System.Text.Json;

namespace TodoistRoulette.Core;

public sealed record AppSettings(string? TodoistToken, HotkeyGesture Hotkey)
{
    /// <summary>
    /// UI language. Declared as an init-only property (not a primary-constructor parameter) so the
    /// existing 2-argument <c>AppSettings(token, hotkey)</c> construction keeps working and legacy
    /// callers default to Russian.
    /// </summary>
    public AppLanguage Language { get; init; } = AppLanguage.Russian;

    public static AppSettings Default => new(null, HotkeyGesture.Default);
}

public sealed class SettingsStore
{
    private readonly ISecretProtector _protector;
    private readonly string _settingsPath;

    public SettingsStore(ISecretProtector protector, string? settingsPath = null)
    {
        _protector = protector;
        _settingsPath = settingsPath ?? GetDefaultSettingsPath();
    }

    public string SettingsPath => _settingsPath;

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
        {
            return AppSettings.Default;
        }

        await using var stream = File.OpenRead(_settingsPath);
        var stored = await JsonSerializer.DeserializeAsync(stream, SettingsJsonContext.Default.StoredSettings, cancellationToken);
        if (stored is null)
        {
            return AppSettings.Default;
        }

        string? token = null;
        if (!string.IsNullOrWhiteSpace(stored.ProtectedTodoistToken))
        {
            try
            {
                token = _protector.Unprotect(stored.ProtectedTodoistToken);
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                token = null;
            }
        }

        var hotkey = HotkeyGesture.TryParse(stored.Hotkey, out var parsed)
            ? parsed
            : HotkeyGesture.Default;

        var language = Enum.TryParse<AppLanguage>(stored.Language, ignoreCase: true, out var parsedLanguage)
            ? parsedLanguage
            : AppLanguage.Russian;

        return new AppSettings(token, hotkey) { Language = language };
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);

        var stored = new StoredSettings
        {
            ProtectedTodoistToken = string.IsNullOrWhiteSpace(settings.TodoistToken)
                ? null
                : _protector.Protect(settings.TodoistToken),
            Hotkey = settings.Hotkey.ToString(),
            Language = settings.Language.ToString()
        };

        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, stored, SettingsJsonContext.Default.StoredSettings, cancellationToken);
    }

    private static string GetDefaultSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "TodoistRoulette", "settings.json");
    }
}

public sealed class StoredSettings
{
    public string? ProtectedTodoistToken { get; set; }

    public string? Hotkey { get; set; }

    public string? Language { get; set; }
}
