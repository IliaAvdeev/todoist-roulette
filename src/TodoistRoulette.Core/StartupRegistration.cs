namespace TodoistRoulette.Core;

public interface IStartupCommandStore
{
    string? Read(string name);

    void Write(string name, string command);
}

public sealed class StartupRegistration
{
    public const string EntryName = "TodoistRoulette";
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly IStartupCommandStore _store;
    private readonly string _entryName;

    public StartupRegistration(IStartupCommandStore store, string entryName = EntryName)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _entryName = string.IsNullOrWhiteSpace(entryName)
            ? throw new ArgumentException("Startup entry name is required.", nameof(entryName))
            : entryName;
    }

    public bool EnsureRegistered(string executablePath)
    {
        var command = BuildCommand(executablePath);
        if (string.Equals(_store.Read(_entryName), command, StringComparison.Ordinal))
        {
            return false;
        }

        _store.Write(_entryName, command);
        return true;
    }

    public static string BuildCommand(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException("Executable path is required.", nameof(executablePath));
        }

        if (executablePath.Contains('"', StringComparison.Ordinal))
        {
            throw new ArgumentException("Executable path cannot contain quotes.", nameof(executablePath));
        }

        return $"\"{Path.GetFullPath(executablePath)}\"";
    }
}
