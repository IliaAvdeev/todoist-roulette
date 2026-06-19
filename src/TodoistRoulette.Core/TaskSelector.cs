namespace TodoistRoulette.Core;

public sealed class TaskSelector
{
    public TodoistTaskItem? PickNext(
        IReadOnlyCollection<TodoistTaskItem> tasks,
        string? currentUserId,
        string? previousTaskId,
        DateOnly today,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        random ??= Random.Shared;
        var eligible = tasks.Where(static task => !task.IsCompleted).ToArray();
        if (eligible.Length == 0)
        {
            return null;
        }

        var preferred = BuildAssignmentGroups(eligible, currentUserId)
            .Select(assignmentGroup => PickDateGroup(assignmentGroup, today))
            .FirstOrDefault(static group => group.Count > 0);

        if (preferred is null || preferred.Count == 0)
        {
            return null;
        }

        var pool = preferred;
        if (!string.IsNullOrWhiteSpace(previousTaskId) && preferred.Count > 1)
        {
            var withoutPrevious = preferred
                .Where(task => !string.Equals(task.Id, previousTaskId, StringComparison.Ordinal))
                .ToArray();

            if (withoutPrevious.Length > 0)
            {
                pool = withoutPrevious;
            }
        }

        return pool[random.Next(pool.Count)];
    }

    private static IEnumerable<IReadOnlyList<TodoistTaskItem>> BuildAssignmentGroups(
        IReadOnlyList<TodoistTaskItem> tasks,
        string? currentUserId)
    {
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            yield return tasks
                .Where(task => string.Equals(task.AssigneeId, currentUserId, StringComparison.Ordinal))
                .ToArray();
        }

        yield return tasks
            .Where(static task => string.IsNullOrWhiteSpace(task.AssigneeId))
            .ToArray();

        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            yield return tasks
                .Where(static task => !string.IsNullOrWhiteSpace(task.AssigneeId))
                .ToArray();
        }
    }

    private static IReadOnlyList<TodoistTaskItem> PickDateGroup(IReadOnlyList<TodoistTaskItem> tasks, DateOnly today)
    {
        if (tasks.Count == 0)
        {
            return Array.Empty<TodoistTaskItem>();
        }

        var overdue = tasks.Where(task => task.DueDate is not null && task.DueDate < today).ToArray();
        if (overdue.Length > 0)
        {
            return overdue;
        }

        var dueToday = tasks.Where(task => task.DueDate == today).ToArray();
        if (dueToday.Length > 0)
        {
            return dueToday;
        }

        var datedFuture = tasks
            .Where(task => task.DueDate is not null && task.DueDate > today)
            .GroupBy(task => task.DueDate)
            .OrderBy(group => group.Key)
            .FirstOrDefault();

        if (datedFuture is not null)
        {
            return datedFuture.ToArray();
        }

        return tasks.Where(static task => task.DueDate is null).ToArray();
    }
}
