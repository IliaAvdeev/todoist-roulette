namespace TodoistRoulette.Core;

/// <summary>
/// Walks down a strict priority ladder of buckets, serving a random task from the highest
/// bucket that still has tasks the user has not been shown yet:
/// assigned to me: overdue → due today → due in the future → no date; then tasks not
/// assigned to anyone (same date order), then tasks assigned to others.
/// Skipping is remembered: pressing "next task" past a task marks it as shown, and once
/// every task of a bucket has been shown the next bucket down is used — the app does not
/// jump back to the tasks that were just skipped. A task is never served twice in a row;
/// after every eligible task has been shown once, the cycle restarts from the top bucket.
/// </summary>
public sealed class TaskSelector
{
    private const int DateBucketCount = 4; // overdue, today, future, no date

    private readonly HashSet<string> _playedIds = new(StringComparer.Ordinal);
    private string? _lastServedId;

    /// <summary>
    /// Clears the skip progression (the set of already-shown tasks) so the next pick starts
    /// from the top bucket again. Called when the task cache is re-synced with Todoist: new
    /// or updated tasks must be selected by the rules from scratch, not filtered by the
    /// skips made against the stale list.
    /// </summary>
    public void Reset()
    {
        _playedIds.Clear();
    }

    public TodoistTaskItem? PickNext(
        IReadOnlyCollection<TodoistTaskItem> tasks,
        string? currentUserId,
        DateOnly today,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        random ??= Random.Shared;
        var eligible = tasks.Where(static task => !task.IsCompleted).ToArray();
        if (eligible.Length == 0)
        {
            _playedIds.Clear();
            _lastServedId = null;
            return null;
        }

        var bestRank = FindBestRank(eligible, currentUserId, today);
        if (bestRank == int.MaxValue)
        {
            // Every task has been shown once — start a fresh cycle from the top bucket.
            _playedIds.Clear();
            bestRank = FindBestRank(eligible, currentUserId, today);
        }

        List<TodoistTaskItem> candidates = new();
        for (var i = 0; i < eligible.Length; i++)
        {
            var task = eligible[i];
            if (_playedIds.Contains(task.Id) || BucketRank(task, currentUserId, today) != bestRank)
            {
                continue;
            }

            candidates.Add(task);
        }

        var picked = candidates[random.Next(candidates.Count)];
        if (candidates.Count > 1 && string.Equals(picked.Id, _lastServedId, StringComparison.Ordinal))
        {
            // Only reachable right after a cycle restart: never serve the task that is
            // already on screen while another candidate exists.
            picked = candidates.First(task => !string.Equals(task.Id, _lastServedId, StringComparison.Ordinal));
        }

        _playedIds.Add(picked.Id);
        _lastServedId = picked.Id;
        return picked;
    }

    private int FindBestRank(IReadOnlyList<TodoistTaskItem> eligible, string? currentUserId, DateOnly today)
    {
        var best = int.MaxValue;
        for (var i = 0; i < eligible.Count; i++)
        {
            if (_playedIds.Contains(eligible[i].Id))
            {
                continue;
            }

            var rank = BucketRank(eligible[i], currentUserId, today);
            if (rank < best)
            {
                best = rank;
            }
        }

        return best;
    }

    // Flat priority ladder. 0-3: assigned to the current user (overdue, today, future, no
    // date); 4-7: unassigned; 8-11: assigned to someone else. A lower rank is served first,
    // and a bucket is only left once all of its tasks have been shown.
    private static int BucketRank(TodoistTaskItem task, string? currentUserId, DateOnly today)
    {
        var dateRank = task.DueDate switch
        {
            null => 3,
            var due when due < today => 0,
            var due when due == today => 1,
            _ => 2
        };

        if (!string.IsNullOrWhiteSpace(currentUserId) &&
            string.Equals(task.AssigneeId, currentUserId, StringComparison.Ordinal))
        {
            return dateRank;
        }

        return string.IsNullOrWhiteSpace(task.AssigneeId)
            ? DateBucketCount + dateRank
            : 2 * DateBucketCount + dateRank;
    }
}
