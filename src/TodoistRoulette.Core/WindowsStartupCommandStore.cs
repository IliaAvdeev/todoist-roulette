using Microsoft.Win32;
using System.Runtime.Versioning;

namespace TodoistRoulette.Core;

[SupportedOSPlatform("windows")]
public sealed class WindowsStartupCommandStore : IStartupCommandStore
{
    public string? Read(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegistration.RunKeyPath, writable: false);
        return key?.GetValue(name) as string;
    }

    public void Write(string name, string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(StartupRegistration.RunKeyPath, writable: true);
        if (key is null)
        {
            throw new InvalidOperationException("Unable to open Windows startup registry key.");
        }

        key.SetValue(name, command, RegistryValueKind.String);
    }
}
