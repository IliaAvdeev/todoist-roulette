namespace TodoistRoulette.Core;

/// <summary>
/// Walks down a strict priority ladder of buckets, serving a random task from the highest
/// bucket that still has tasks the user has not been shown yet.
/// Date urgency is the primary criterion: overdue → due today → due in the future → no date.
/// Within one date bucket tasks assigned to the current user come first, then tasks not
/// assigned to anyone; tasks assigned to other people are the last resort, after every
/// own or unassigned task regardless of its date.
/// Skipping is remembered: pressing "next task" past a task marks it as shown, and once
/// every task of a bucket has been shown the next bucket down is used — the app does not
/// jump back to the tasks that were just skipped. A task is never served twice in a row;
/// after every eligible task has been shown once, the cycle restarts from the top bucket.
/// </summary>
public sealed class TaskSelector
{
    private const int DateBucketCount = 4; // overdue, today, future, no date
    private const int OtherPeopleBaseRank = 2 * DateBucketCount;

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

    /// <summary>
    /// Returns true when <paramref name="task"/> belongs to the bucket the ladder would serve
    /// next — i.e. it is still a valid card after the cache was refreshed. The UI uses this to
    /// decide whether the on-screen task may stay: a task whose due date or assignee was edited
    /// in Todoist can drop out of the top bucket and must be replaced instead of being offered
    /// until the app is restarted. Call after <see cref="Reset"/> with the refreshed snapshot.
    /// </summary>
    public bool IsInTopBucket(
        TodoistTaskItem task,
        IReadOnlyCollection<TodoistTaskItem> tasks,
        string? currentUserId,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        if (task.IsCompleted)
        {
            return false;
        }

        var eligible = tasks.Where(static candidate => !candidate.IsCompleted).ToArray();
        if (eligible.Length == 0)
        {
            return false;
        }

        var bestRank = FindBestRank(eligible, currentUserId, today);
        if (bestRank == int.MaxValue)
        {
            // Mirrors PickNext: every task has been shown, so the ladder restarts from the top.
            bestRank = MinBucketRank(eligible, currentUserId, today);
        }

        return bestRank != int.MaxValue && BucketRank(task, currentUserId, today) == bestRank;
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

    private static int MinBucketRank(IReadOnlyList<TodoistTaskItem> eligible, string? currentUserId, DateOnly today)
    {
        var best = int.MaxValue;
        for (var i = 0; i < eligible.Count; i++)
        {
            var rank = BucketRank(eligible[i], currentUserId, today);
            if (rank < best)
            {
                best = rank;
            }
        }

        return best;
    }

    // Date urgency dominates the ladder; the assignee only orders tasks inside one date bucket.
    // 0-7: own or unassigned tasks — <see cref="DateBucketCount"/> buckets (overdue, today,
    // future, no date), each split into "assigned to me" then "unassigned". 8-11: tasks
    // assigned to someone else, in the same date order, after everything else. A lower rank is
    // served first, and a bucket is only left once all of its tasks have been shown.
    private static int BucketRank(TodoistTaskItem task, string? currentUserId, DateOnly today)
    {
        var dateRank = task.DueDate switch
        {
            null => 3,
            var due when due < today => 0,
            var due when due == today => 1,
            _ => 2
        };

        if (!string.IsNullOrWhiteSpace(task.AssigneeId) &&
            !string.Equals(task.AssigneeId, currentUserId, StringComparison.Ordinal))
        {
            // Someone else's task — always after the user's own and unassigned work.
            return OtherPeopleBaseRank + dateRank;
        }

        var assignedToMe = !string.IsNullOrWhiteSpace(currentUserId) &&
                           string.Equals(task.AssigneeId, currentUserId, StringComparison.Ordinal);
        return dateRank * 2 + (assignedToMe ? 0 : 1);
    }
}
