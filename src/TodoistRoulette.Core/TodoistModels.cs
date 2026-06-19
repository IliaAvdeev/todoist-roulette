namespace TodoistRoulette.Core;

/// <summary>
/// Task priority, normalized to P1 (highest) .. P4 (lowest). Todoist's API uses the inverse
/// numeric convention (4 = P1 highest .. 1 = P4 lowest); see <see cref="TodoistPriority"/>.
/// </summary>
public enum TodoistPriority
{
    P1 = 1,
    P2 = 2,
    P3 = 3,
    P4 = 4
}

public sealed record TodoistTaskItem(
    string Id,
    string Content,
    DateOnly? DueDate,
    string? AssigneeId,
    bool IsCompleted = false,
    TodoistPriority Priority = TodoistPriority.P4,
    string? ProjectName = null)
{
    public string SafeTitle => string.IsNullOrWhiteSpace(Content) ? $"Task {Id}" : Content.Trim();
}

public sealed record TodoistSnapshot(
    string? CurrentUserId,
    IReadOnlyList<TodoistTaskItem> Tasks);
