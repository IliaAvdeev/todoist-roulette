using System.Text.Json.Serialization;

namespace TodoistRoulette.Core;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(StoredSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
