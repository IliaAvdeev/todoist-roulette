using Microsoft.Win32;
using TodoistRoulette.Core;

namespace TodoistRoulette.WinForms;

/// <summary>
/// Detects the Windows app theme (AppsUseLightTheme) and keeps <see cref="AppTheme"/> in sync,
/// reacting to runtime theme changes via <see cref="SystemEvents.UserPreferenceChanged"/>.
/// </summary>
internal sealed class WindowsThemeWatcher : IDisposable
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightThemeValue = "AppsUseLightTheme";

    private readonly Action _onThemeChanged;
    private bool _disposed;

    public WindowsThemeWatcher(Action onThemeChanged)
    {
        _onThemeChanged = onThemeChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    /// <summary>Reads the registry and applies the matching palette. Call once at startup.</summary>
    public void ApplyCurrentTheme()
    {
        AppTheme.SetTheme(AppThemeRules.IsLightThemeFromRegistry(ReadAppsUseLightTheme()));
        // Always notify so the UI re-reads the now-active palette (e.g. _titleLabel.ForeColor
        // was set from the default light palette before this call and must be refreshed).
        _onThemeChanged();
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle or UserPreferenceCategory.Color))
        {
            return;
        }

        var isLight = AppThemeRules.IsLightThemeFromRegistry(ReadAppsUseLightTheme());
        if (AppTheme.SetTheme(isLight))
        {
            _onThemeChanged();
        }
    }

    private static int? ReadAppsUseLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue(AppsUseLightThemeValue) as int?;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }
}
