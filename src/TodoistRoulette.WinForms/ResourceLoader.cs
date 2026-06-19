namespace TodoistRoulette.WinForms;

internal static class ResourceLoader
{
    public static Icon LoadTrayIcon()
    {
        return LoadEmbeddedIcon("TodoistRoulette.WinForms.Assets.Tray.ico") ?? SystemIcons.Application;
    }

    public static Icon LoadAppIcon()
    {
        var embedded = LoadEmbeddedIcon("TodoistRoulette.WinForms.Assets.App.ico");
        if (embedded is not null)
        {
            return embedded;
        }

        var extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        return extracted ?? LoadTrayIcon();
    }

    private static Icon? LoadEmbeddedIcon(string logicalName)
    {
        var assembly = typeof(ResourceLoader).Assembly;
        using var stream = assembly.GetManifestResourceStream(logicalName);
        if (stream is null)
        {
            return null;
        }

        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }
}
