using System.Net.Http.Headers;
using System.Text.Json;

namespace TodoistRoulette.Core;

public interface ITodoistClient
{
    Task<TodoistSnapshot> GetSnapshotAsync(string token, CancellationToken cancellationToken = default);
    Task CompleteTaskAsync(string token, string taskId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lightweight token check: returns true if the token authenticates against the Todoist API.
    /// Throws <see cref="TodoistApiException"/> for non-auth failures (network/unavailable) so the
    /// caller can distinguish "wrong token" from "couldn't reach Todoist".
    /// </summary>
    Task<bool> ValidateTokenAsync(string token, CancellationToken cancellationToken = default);
}

public sealed class TodoistRestClient : ITodoistClient
{
    private static readonly Uri TasksEndpoint = new("https://api.todoist.com/api/v1/tasks");
    private static readonly Uri ProjectsEndpoint = new("https://api.todoist.com/api/v1/projects");
    private static readonly Uri SyncEndpoint = new("https://api.todoist.com/sync/v9/sync");
    private const int TasksPageLimit = 200;
    private readonly HttpClient _httpClient;

    public TodoistRestClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task CompleteTaskAsync(string token, string taskId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new TodoistApiException(TodoistApiFailureKind.Authentication, "Todoist token is empty.");
        }

        var endpoint = new Uri($"https://api.todoist.com/api/v1/tasks/{Uri.EscapeDataString(taskId)}/close");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw CreateHttpException(response, "Todoist complete task request failed");
        }
    }

    public async Task<bool> ValidateTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        // A single small tasks page is enough to exercise authentication.
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildTasksPageUri(null));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return true;
        }

        var statusCode = (int)response.StatusCode;
        if (statusCode is 401 or 403)
        {
            return false;
        }

        throw CreateHttpException(response, "Todoist token check failed");
    }

    public async Task<TodoistSnapshot> GetSnapshotAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new TodoistApiException(TodoistApiFailureKind.Authentication, "Todoist token is empty.");
        }

        // Resolve project names first so each task can be populated as it is parsed. A failed
        // projects fetch degrades gracefully: the map is empty and tasks keep a null ProjectName,
        // mirroring the "keeps tasks when user sync fails" behavior.
        var projectNames = await TryGetProjectNamesAsync(token, cancellationToken);
        var tasks = await GetTasksAsync(token, projectNames, cancellationToken);
        var currentUserId = await TryGetCurrentUserIdAsync(token, cancellationToken);
        return new TodoistSnapshot(currentUserId, tasks);
    }

    private async Task<IReadOnlyDictionary<string, string>> TryGetProjectNamesAsync(string token, CancellationToken cancellationToken)
    {
        try
        {
            return await GetProjectNamesAsync(token, cancellationToken);
        }
        catch (Exception ex) when (ex is TodoistApiException or HttpRequestException or TaskCanceledException or JsonException)
        {
            return EmptyProjectNames;
        }
    }

    private static readonly IReadOnlyDictionary<string, string> EmptyProjectNames =
        new Dictionary<string, string>(StringComparer.Ordinal);

    private async Task<IReadOnlyDictionary<string, string>> GetProjectNamesAsync(string token, CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        string? cursor = null;
        var seenCursors = new HashSet<string>(StringComparer.Ordinal);

        do
        {
            if (!string.IsNullOrWhiteSpace(cursor) && !seenCursors.Add(cursor))
            {
                break;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, BuildProjectsPageUri(cursor));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateHttpException(response, "Todoist projects request failed");
            }

            using var document = await ReadJsonDocumentAsync(response, cancellationToken);
            cursor = AppendProjectsFromResponse(document.RootElement, map);
        }
        while (!string.IsNullOrWhiteSpace(cursor));

        return map;
    }

    private static Uri BuildProjectsPageUri(string? cursor)
    {
        var builder = new UriBuilder(ProjectsEndpoint)
        {
            Query = string.IsNullOrWhiteSpace(cursor)
                ? $"limit={TasksPageLimit}"
                : $"limit={TasksPageLimit}&cursor={Uri.EscapeDataString(cursor)}"
        };

        return builder.Uri;
    }

    private static string? AppendProjectsFromResponse(JsonElement root, Dictionary<string, string> map)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            AppendProjects(root.EnumerateArray(), map);
            return null;
        }

        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("results", out var results) &&
            results.ValueKind == JsonValueKind.Array)
        {
            AppendProjects(results.EnumerateArray(), map);
            return ReadNextCursor(root);
        }

        throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist projects response did not contain a supported projects collection.");
    }

    private static void AppendProjects(IEnumerable<JsonElement> items, Dictionary<string, string> map)
    {
        foreach (var item in items)
        {
            var id = ReadPropertyString(item, "id");
            var name = ReadPropertyString(item, "name");
            if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name))
            {
                map[id] = name;
            }
        }
    }

    private async Task<string?> TryGetCurrentUserIdAsync(string token, CancellationToken cancellationToken)
    {
        try
        {
            return await GetCurrentUserIdAsync(token, cancellationToken);
        }
        catch (Exception ex) when (ex is TodoistApiException or HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private async Task<string> GetCurrentUserIdAsync(string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, SyncEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("sync_token", "*"),
            new KeyValuePair<string, string>("resource_types", "[\"user\"]")
        ]);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw CreateHttpException(response, "Todoist user request failed");
        }

        using var document = await ReadJsonDocumentAsync(response, cancellationToken);

        if (document.RootElement.TryGetProperty("user", out var user) &&
            user.TryGetProperty("id", out var id) &&
            TryReadString(id, out var userId) &&
            !string.IsNullOrWhiteSpace(userId))
        {
            return userId;
        }

        throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist user id was not returned.");
    }

    private async Task<IReadOnlyList<TodoistTaskItem>> GetTasksAsync(string token, IReadOnlyDictionary<string, string> projectNames, CancellationToken cancellationToken)
    {
        var tasks = new List<TodoistTaskItem>();
        string? cursor = null;
        var seenCursors = new HashSet<string>(StringComparer.Ordinal);

        do
        {
            if (!string.IsNullOrWhiteSpace(cursor) && !seenCursors.Add(cursor))
            {
                throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist tasks pagination cursor repeated.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, BuildTasksPageUri(cursor));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateHttpException(response, "Todoist tasks request failed");
            }

            using var document = await ReadJsonDocumentAsync(response, cancellationToken);
            cursor = AppendTasksFromResponse(document.RootElement, tasks, projectNames);
        }
        while (!string.IsNullOrWhiteSpace(cursor));

        return tasks;
    }

    private static Uri BuildTasksPageUri(string? cursor)
    {
        var builder = new UriBuilder(TasksEndpoint)
        {
            Query = string.IsNullOrWhiteSpace(cursor)
                ? $"limit={TasksPageLimit}"
                : $"limit={TasksPageLimit}&cursor={Uri.EscapeDataString(cursor)}"
        };

        return builder.Uri;
    }

    private static string? AppendTasksFromResponse(JsonElement root, List<TodoistTaskItem> tasks, IReadOnlyDictionary<string, string> projectNames)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            AppendTasks(root.EnumerateArray(), tasks, projectNames);
            return null;
        }

        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("results", out var results) &&
            results.ValueKind == JsonValueKind.Array)
        {
            AppendTasks(results.EnumerateArray(), tasks, projectNames);
            return ReadNextCursor(root);
        }

        throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist tasks response did not contain a supported tasks collection.");
    }

    private static void AppendTasks(IEnumerable<JsonElement> items, List<TodoistTaskItem> tasks, IReadOnlyDictionary<string, string> projectNames)
    {
        foreach (var item in items)
        {
            var id = ReadPropertyString(item, "id");
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var content = ReadPropertyString(item, "content") ?? $"Task {id}";
            var assigneeId = ReadFirstPropertyString(item, "responsible_uid", "assignee_id", "responsible_id");
            var completed = ReadFirstPropertyBool(item, "is_completed", "checked", "is_deleted");
            var dueDate = ReadDueDate(item);
            var priority = ReadPriority(item);

            var projectId = ReadPropertyString(item, "project_id");
            string? projectName = null;
            if (!string.IsNullOrWhiteSpace(projectId))
            {
                projectNames.TryGetValue(projectId, out projectName);
            }

            tasks.Add(new TodoistTaskItem(id, content, dueDate, assigneeId, completed, priority, projectName));
        }
    }

    // Todoist's API numbers priority inversely: 4 = P1 (highest) .. 1 = P4 (lowest).
    // When absent or out of range, default to the lowest priority (P4).
    private static TodoistPriority ReadPriority(JsonElement item)
    {
        if (item.TryGetProperty("priority", out var property) &&
            property.ValueKind == JsonValueKind.Number &&
            property.TryGetInt32(out var apiPriority))
        {
            return apiPriority switch
            {
                4 => TodoistPriority.P1,
                3 => TodoistPriority.P2,
                2 => TodoistPriority.P3,
                _ => TodoistPriority.P4
            };
        }

        return TodoistPriority.P4;
    }

    private static TodoistApiException CreateHttpException(HttpResponseMessage response, string prefix)
    {
        var statusCode = (int)response.StatusCode;
        var kind = statusCode switch
        {
            401 or 403 => TodoistApiFailureKind.Authentication,
            >= 500 => TodoistApiFailureKind.Unavailable,
            _ => TodoistApiFailureKind.BadResponse
        };

        return new TodoistApiException(kind, $"{prefix}: {statusCode} {response.ReasonPhrase}");
    }

    private static async Task<JsonDocument> ReadJsonDocumentAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist response was not valid JSON.", ex);
        }
    }

    private static DateOnly? ReadDueDate(JsonElement item)
    {
        if (!item.TryGetProperty("due", out var due) || due.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        var dateValue = ReadPropertyString(due, "date") ?? ReadPropertyString(due, "datetime");
        if (string.IsNullOrWhiteSpace(dateValue))
        {
            return null;
        }

        var datePart = dateValue.Length >= 10 ? dateValue[..10] : dateValue;
        return DateOnly.TryParse(datePart, out var date) ? date : null;
    }

    private static string? ReadPropertyString(JsonElement item, string propertyName)
    {
        return item.TryGetProperty(propertyName, out var property) && TryReadString(property, out var value)
            ? value
            : null;
    }

    private static bool ReadPropertyBool(JsonElement item, string propertyName)
    {
        return item.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.True;
    }

    private static string? ReadFirstPropertyString(JsonElement item, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            var value = ReadPropertyString(item, propertyName);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static bool ReadFirstPropertyBool(JsonElement item, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (ReadPropertyBool(item, propertyName))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ReadNextCursor(JsonElement root)
    {
        if (!root.TryGetProperty("next_cursor", out var cursor) ||
            cursor.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (TryReadString(cursor, out var value))
        {
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        throw new TodoistApiException(TodoistApiFailureKind.BadResponse, "Todoist tasks response returned an invalid pagination cursor.");
    }

    private static bool TryReadString(JsonElement element, out string? value)
    {
        value = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.TryGetInt64(out var number) ? number.ToString() : element.GetRawText(),
            _ => null
        };

        return value is not null;
    }
}
