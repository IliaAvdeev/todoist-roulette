namespace TodoistRoulette.Core;

public static class TodoistDeepLinks
{
    public static string BuildTaskUri(string taskId)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            throw new ArgumentException("Task id cannot be empty.", nameof(taskId));
        }

        return $"todoist://task?id={Uri.EscapeDataString(taskId)}";
    }
}
