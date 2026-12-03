using TodoistRoulette.Core;
using System.Net;
using Microsoft.Win32;

var tests = new (string Name, Action Body)[]
{
    ("assigned overdue beats all other buckets", AssignedOverdueBeatsOtherBuckets),
    ("unassigned overdue is used after assigned pool is empty", UnassignedOverdueAfterAssignedPoolEmpty),
    ("today beats future inside assignment group", TodayBeatsFuture),
    ("every future task belongs to the future bucket", AllFutureTasksShareOneBucket),
    ("undated tasks come after every dated bucket", UndatedTasksComeLast),
    ("unassigned tasks come after all own buckets within a date rank", DateUrgencyBeatsAssignmentGroup),
    ("assigned future task does not overtake own unassigned overdue work", AssignedFutureDoesNotOvertakeOverdueWork),
    ("skipped groups are not revisited until the full cycle completes", SkippedGroupsAreNotRevisited),
    ("next task never serves the task just shown", NextTaskNeverServesJustShownTask),
    ("tasks added by a sync become reachable immediately", NewBucketTasksBecomeReachable),
    ("sync reset clears the skip progression", SyncResetClearsSkipProgression),
    ("synced task stays offered while it is still in the top bucket", CurrentTaskStaysInTopBucket),
    ("synced task drops out when its due date moves down the ladder", CurrentTaskDropsOutAfterDueDateMoved),
    ("sole synced task stays offered even with a later due date", SoleTaskStaysInTopBucket),
    ("completed synced task is never in the top bucket", CompletedTaskIsNotInTopBucket),
    ("single remaining task is returned even when repeated", SingleRemainingTaskReturned),
    ("fully completed task list yields no selection", CompletedTaskListYieldsNothing),
    ("selection stays under one second for large cache", SelectionPerformance),
    ("hotkey parsing roundtrips", HotkeyParsingRoundTrips),
    ("default hotkey selector keeps first candidate when free", DefaultHotkeySelectorKeepsFirstCandidate),
    ("default hotkey selector skips occupied candidates", DefaultHotkeySelectorSkipsOccupiedCandidates),
    ("default hotkey selector does not fallback for custom hotkeys", DefaultHotkeySelectorDoesNotFallbackForCustomHotkey),
    ("settings store persists selected fallback hotkey", SettingsStorePersistsSelectedFallbackHotkey),
    ("startup registration writes run command idempotently", StartupRegistrationWritesRunCommandIdempotently),
    ("startup registration updates stale executable path", StartupRegistrationUpdatesStaleExecutablePath),
    ("windows startup command store writes hkcu run value", WindowsStartupCommandStoreWritesHkcuRunValue),
    ("single instance gate allows only one primary owner", SingleInstanceGateAllowsOnlyOnePrimary),
    ("todoist deep link is built correctly", DeepLinkIsBuiltCorrectly),
    ("settings store does not persist plaintext token", SettingsStoreProtectsToken),
    ("todoist client reads api v1 paged task results", TodoistClientReadsApiV1PagedTaskResults),
    ("todoist client accepts legacy array task response", TodoistClientAcceptsLegacyArrayTaskResponse),
    ("todoist client keeps successful tasks when user sync is unavailable", TodoistClientKeepsTasksWhenUserSyncFails),
    ("todoist client keeps tasks when projects fetch fails", TodoistClientKeepsTasksWhenProjectsFetchFails),
    ("russian due line formats frozen strings", RussianDueLineFormatsFrozenStrings),
    ("russian day pluralization handles boundaries", RussianDayPluralizationHandlesBoundaries),
    ("russian task count pluralization handles boundaries", RussianTaskCountPluralizationHandlesBoundaries),
    ("english due line formats frozen strings", EnglishDueLineFormatsFrozenStrings),
    ("english day pluralization handles boundaries", EnglishDayPluralizationHandlesBoundaries),
    ("english task count pluralization handles boundaries", EnglishTaskCountPluralizationHandlesBoundaries),
    ("strings dispatch follows active language", StringsDispatchFollowsActiveLanguage),
    ("settings store round-trips english language", SettingsStoreRoundTripsEnglishLanguage),
    ("settings store defaults missing language to russian", SettingsStoreDefaultsMissingLanguageToRussian),
    ("priority stripe color decision follows urgency rule", PriorityStripeColorDecisionFollowsUrgencyRule),
    ("apps use light theme decision maps registry value", AppsUseLightThemeDecisionMapsRegistryValue),
    ("markdown inline parses bold links and plain text", MarkdownInlineParsesBoldLinksAndPlainText),
    ("blank token fails locally without http calls", BlankTokenFailsWithoutHttpCalls),
    ("auth failures map to check token status", AuthFailuresMapToCheckToken),
    ("5xx failures map to unavailable status", ServerFailuresMapToUnavailable),
    ("network failures map to unavailable status", NetworkFailuresMapToUnavailable),
    ("timeout failures map to unavailable status", TimeoutFailuresMapToUnavailable),
    ("malformed task responses map to bad response status", MalformedResponsesMapToBadResponse),
    ("unsupported task responses map to bad response status", UnsupportedResponsesMapToBadResponse),
    ("zero task cache is stable", ZeroTaskCacheIsStable),
    ("taskbar reactivation minimizes a visible foreground window", TaskbarReactivationMinimizesVisibleForeground),
    ("taskbar reactivation surfaces a visible background window", TaskbarReactivationSurfacesVisibleBackground),
    ("taskbar reactivation surfaces a hidden window", TaskbarReactivationSurfacesHiddenWindow),
    ("taskbar reactivation surfaces a minimized window", TaskbarReactivationSurfacesMinimizedWindow),
    ("startup registration run key is not a keyboard layout key", StartupRegistrationRunKeyIsNotKeyboardLayoutKey),
    ("borderless window style sets the minimize box bit", BorderlessWindowStyleSetsMinimizeBox),
    ("borderless window style is idempotent", BorderlessWindowStyleIsIdempotent),
    ("borderless window style preserves other bits", BorderlessWindowStylePreservesOtherBits)
};

var failed = 0;
foreach (var test in tests)
{
    try
    {
        test.Body();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL {test.Name}: {ex.Message}");
    }
}

Console.WriteLine(failed == 0 ? $"ALL PASS ({tests.Length})" : $"FAILED {failed}/{tests.Length}");
return failed == 0 ? 0 : 1;

static void AssignedOverdueBeatsOtherBuckets()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("unassigned-overdue", today.AddDays(-5), null),
        Task("mine-future", today.AddDays(1), "me"),
        Task("mine-overdue", today.AddDays(-1), "me"),
        Task("mine-today", today, "me")
    };

    var selected = new TaskSelector().PickNext(tasks, "me", today, new Random(1));
    AssertEqual("mine-overdue", selected?.Id);
}

static void UnassignedOverdueAfterAssignedPoolEmpty()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("other-overdue", today.AddDays(-1), "other"),
        Task("unassigned-overdue", today.AddDays(-1), null),
        Task("unassigned-today", today, null)
    };

    var selected = new TaskSelector().PickNext(tasks, "me", today, new Random(1));
    AssertEqual("unassigned-overdue", selected?.Id);
}

static void TodayBeatsFuture()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("mine-future", today.AddDays(1), "me"),
        Task("mine-today", today, "me")
    };

    var selected = new TaskSelector().PickNext(tasks, "me", today, new Random(1));
    AssertEqual("mine-today", selected?.Id);
}

static void AllFutureTasksShareOneBucket()
{
    // The future bucket holds ALL future-dated tasks, not only the nearest date —
    // after the nearest one is shown, later ones must still come before undated tasks.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("mine-undated", null, "me"),
        Task("mine-later", today.AddDays(8), "me"),
        Task("mine-nearest", today.AddDays(2), "me")
    };
    var selector = new TaskSelector();

    var first = selector.PickNext(tasks, "me", today, new Random(1))!;
    var second = selector.PickNext(tasks, "me", today, new Random(2))!;

    if (first.Id is not ("mine-nearest" or "mine-later") || second.Id is not ("mine-nearest" or "mine-later"))
    {
        throw new InvalidOperationException($"Expected two future tasks, got '{first.Id}' then '{second.Id}'.");
    }

    AssertEqual(2, new[] { first.Id, second.Id }.Distinct().Count());
}

static void UndatedTasksComeLast()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("mine-undated", null, "me"),
        Task("mine-future", today.AddDays(3), "me")
    };

    var selected = new TaskSelector().PickNext(tasks, "me", today, new Random(1));
    AssertEqual("mine-future", selected?.Id);
}

static void DateUrgencyBeatsAssignmentGroup()
{
    // Date urgency is primary: an overdue task nobody is assigned to still goes before the
    // user's own undated task — ownership only orders tasks inside one date bucket.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("mine-undated", null, "me"),
        Task("unassigned-overdue", today.AddDays(-1), null)
    };

    var selected = new TaskSelector().PickNext(tasks, "me", today, new Random(1));
    AssertEqual("unassigned-overdue", selected?.Id);
}

static void AssignedFutureDoesNotOvertakeOverdueWork()
{
    // Regression: a task assigned to the current user next month must not jump ahead of
    // his own overdue or due-today work (unassigned personal tasks included).
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("mine-next-month", today.AddDays(30), "me"),
        Task("unassigned-overdue-1", today.AddDays(-5), null),
        Task("unassigned-overdue-2", today.AddDays(-2), null),
        Task("unassigned-today-1", today, null),
        Task("unassigned-today-2", today, null)
    };
    var selector = new TaskSelector();

    var order = new List<string>();
    for (var i = 0; i < tasks.Length; i++)
    {
        order.Add(selector.PickNext(tasks, "me", today, new Random(i))!.Id);
    }

    var expected = new[]
    {
        "overdue", "overdue", "today", "today", "future"
    };

    var buckets = order.Select(id => id switch
    {
        _ when id.StartsWith("unassigned-overdue") => "overdue",
        _ when id.StartsWith("unassigned-today") => "today",
        _ => "future"
    }).ToArray();

    if (!buckets.SequenceEqual(expected))
    {
        throw new InvalidOperationException($"Expected overdue/today work first, got '{string.Join(",", order)}'.");
    }
}

static void SkippedGroupsAreNotRevisited()
{
    // The core skip-progression rule: pressing "next" past tasks walks DOWN the ladder and
    // never jumps back to an exhausted bucket. Date urgency comes first, so the overdue
    // unassigned task follows the overdue own tasks and precedes today's own tasks.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("overdue-1", today.AddDays(-2), "me"),
        Task("overdue-2", today.AddDays(-1), "me"),
        Task("overdue-3", today.AddDays(-3), "me"),
        Task("today-1", today, "me"),
        Task("today-2", today, "me"),
        Task("future-1", today.AddDays(5), "me"),
        Task("unassigned-1", today.AddDays(-9), null)
    };
    var selector = new TaskSelector();

    var groups = new List<string>();
    for (var i = 0; i < tasks.Length; i++)
    {
        var picked = selector.PickNext(tasks, "me", today, new Random(i))!;
        groups.Add(picked.Id.Split('-')[0]);
    }

    AssertEqual("overdue,overdue,overdue,unassigned,today,today,future", string.Join(",", groups));
}

static void NextTaskNeverServesJustShownTask()
{
    // Includes the cycle-restart boundary: once everything has been shown, the ladder starts
    // over but must still not put the same task back on screen immediately.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("overdue-1", today.AddDays(-2), "me"),
        Task("overdue-2", today.AddDays(-1), "me"),
        Task("today-1", today, "me"),
        Task("future-1", today.AddDays(5), "me"),
        Task("unassigned-1", today.AddDays(-9), null)
    };
    var selector = new TaskSelector();

    string? lastId = null;
    for (var i = 0; i < 40; i++)
    {
        var id = selector.PickNext(tasks, "me", today, new Random(i))!.Id;
        if (string.Equals(id, lastId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Task '{id}' was served twice in a row.");
        }

        lastId = id;
    }
}

static void NewBucketTasksBecomeReachable()
{
    // A task that appears in the bucket after a sync must not wait for the deck to drain.
    var today = new DateOnly(2026, 4, 26);
    var initial = new[]
    {
        Task("a", today.AddDays(-1), "me"),
        Task("b", today.AddDays(-2), "me")
    };
    var selector = new TaskSelector();
    _ = selector.PickNext(initial, "me", today, new Random(1));

    var grown = initial.Append(Task("c", today.AddDays(-3), "me")).ToArray();
    var pickedNewTask = false;
    for (var i = 0; i < 10 && !pickedNewTask; i++)
    {
        pickedNewTask = selector.PickNext(grown, "me", today, new Random(i))!.Id == "c";
    }

    AssertEqual(true, pickedNewTask);
}

static void SyncResetClearsSkipProgression()
{
    // A successful sync wipes the played set: after skipping through overdue and today's
    // tasks, a Reset must put the ladder back to the top bucket.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("overdue-1", today.AddDays(-2), "me"),
        Task("overdue-2", today.AddDays(-1), "me"),
        Task("today-1", today, "me")
    };
    var selector = new TaskSelector();

    var preReset = new List<string>();
    for (var i = 0; i < 3; i++)
    {
        preReset.Add(selector.PickNext(tasks, "me", today, new Random(i))!.Id);
    }

    // Both overdue tasks were skipped, so the ladder moved on to today's bucket.
    if (preReset[2] != "today-1")
    {
        throw new InvalidOperationException($"Expected the ladder to reach today's bucket, got '{preReset[2]}'.");
    }

    selector.Reset();

    var postReset = selector.PickNext(tasks, "me", today, new Random(3))!;
    if (postReset.Id is not ("overdue-1" or "overdue-2"))
    {
        throw new InvalidOperationException($"Expected an overdue task after sync reset, got '{postReset.Id}'.");
    }
}

static void CurrentTaskStaysInTopBucket()
{
    // After a sync the card may stay only while its bucket is still the one the ladder serves.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("overdue", today.AddDays(-2), "me"),
        Task("today", today, "me")
    };
    var selector = new TaskSelector();
    selector.Reset();

    AssertEqual(true, selector.IsInTopBucket(tasks[0], tasks, "me", today));
    AssertEqual(false, selector.IsInTopBucket(tasks[1], tasks, "me", today));
}

static void CurrentTaskDropsOutAfterDueDateMoved()
{
    // Regression for the reported bug: a task whose due date was pushed to the future in
    // Todoist must stop being offered once another task sits in a more urgent bucket.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[]
    {
        Task("moved-to-future", today.AddDays(7), "me"),
        Task("overdue", today.AddDays(-1), "me")
    };
    var selector = new TaskSelector();
    selector.Reset();

    AssertEqual(false, selector.IsInTopBucket(tasks[0], tasks, "me", today));
    AssertEqual(true, selector.IsInTopBucket(tasks[1], tasks, "me", today));
}

static void SoleTaskStaysInTopBucket()
{
    // No more urgent work exists, so the refreshed task is still the honest offer.
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[] { Task("moved-to-future", today.AddDays(7), "me") };
    var selector = new TaskSelector();
    selector.Reset();

    AssertEqual(true, selector.IsInTopBucket(tasks[0], tasks, "me", today));
}

static void CompletedTaskIsNotInTopBucket()
{
    // A task completed in Todoist must be replaced, not kept on screen.
    var today = new DateOnly(2026, 4, 26);
    var completed = new TodoistTaskItem("done", "done", today, "me", IsCompleted: true);
    var tasks = new[] { completed, Task("open", today.AddDays(9), "me") };
    var selector = new TaskSelector();
    selector.Reset();

    AssertEqual(false, selector.IsInTopBucket(completed, tasks, "me", today));
}

static void SingleRemainingTaskReturned()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[] { Task("only", today, "me") };
    var selector = new TaskSelector();

    // The deck must never dead-end when it is the only task.
    for (var seed = 0; seed < 10; seed++)
    {
        var selected = selector.PickNext(tasks, "me", today, new Random(seed));
        AssertEqual("only", selected?.Id);
    }
}

static void CompletedTaskListYieldsNothing()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = new[] { new TodoistTaskItem("t1", "t1", today, null, IsCompleted: true) };

    AssertEqual(null, new TaskSelector().PickNext(tasks, "me", today, new Random(1)));
}

static void SelectionPerformance()
{
    var today = new DateOnly(2026, 4, 26);
    var tasks = Enumerable.Range(0, 50_000)
        .Select(i => Task($"task-{i}", today.AddDays(i % 30), i % 2 == 0 ? "me" : null))
        .Append(Task("winner", today.AddDays(-1), "me"))
        .ToArray();

    var start = DateTime.UtcNow;
    var selector = new TaskSelector();
    TodoistTaskItem? selected = null;
    for (var i = 0; i < 100; i++)
    {
        selected = selector.PickNext(tasks, "me", today, new Random(i));
    }

    var elapsed = DateTime.UtcNow - start;

    if (selected is null)
    {
        throw new InvalidOperationException("No task was picked from a large cache.");
    }

    if (elapsed >= TimeSpan.FromSeconds(1))
    {
        throw new InvalidOperationException($"Selection took {elapsed.TotalMilliseconds:N0} ms.");
    }
}

static void HotkeyParsingRoundTrips()
{
    if (!HotkeyGesture.TryParse("Ctrl+Alt+R", out var gesture))
    {
        throw new InvalidOperationException("Hotkey did not parse.");
    }

    AssertEqual("Ctrl+Alt+R", gesture.ToString());
    AssertEqual((int)'R', gesture.VirtualKeyCode);
}

static void DefaultHotkeySelectorKeepsFirstCandidate()
{
    var attempts = 0;
    var selected = DefaultHotkeySelector.PickFirstAvailable(_ =>
    {
        attempts++;
        return true;
    });

    AssertEqual(HotkeyGesture.Default, selected);
    AssertEqual(1, attempts);
}

static void DefaultHotkeySelectorSkipsOccupiedCandidates()
{
    var attempts = new List<HotkeyGesture>();
    var selected = DefaultHotkeySelector.PickFirstAvailable(candidate =>
    {
        attempts.Add(candidate);
        return candidate != HotkeyGesture.Default;
    });

    AssertEqual(HotkeyGesture.DefaultCandidates[1], selected);
    AssertEqual(2, attempts.Count);
    AssertEqual(HotkeyGesture.Default, attempts[0]);
    AssertEqual(HotkeyGesture.DefaultCandidates[1], attempts[1]);
}

static void DefaultHotkeySelectorDoesNotFallbackForCustomHotkey()
{
    var custom = new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'X', "X");
    var attempted = false;

    var selected = DefaultHotkeySelector.PickFallbackForFailedHotkey(custom, _ =>
    {
        attempted = true;
        return true;
    });

    AssertEqual(null, selected);
    AssertEqual(false, attempted);
}

static void SettingsStorePersistsSelectedFallbackHotkey()
{
    var path = Path.Combine(Path.GetTempPath(), "todoist-roulette-tests", Guid.NewGuid().ToString("N"), "settings.json");
    var store = new SettingsStore(new FakeProtector(), path);
    var fallback = HotkeyGesture.DefaultCandidates[1];

    store.SaveAsync(new AppSettings(null, fallback)).GetAwaiter().GetResult();
    var loaded = store.LoadAsync().GetAwaiter().GetResult();

    AssertEqual(fallback, loaded.Hotkey);
}

static void StartupRegistrationWritesRunCommandIdempotently()
{
    var store = new FakeStartupCommandStore();
    var registration = new StartupRegistration(store);
    var executablePath = Path.Combine(Path.GetTempPath(), "Todoist Roulette", "TodoistRoulette.exe");

    AssertEqual(true, registration.EnsureRegistered(executablePath));
    AssertEqual(StartupRegistration.BuildCommand(executablePath), store.Read(StartupRegistration.EntryName));
    AssertEqual(1, store.WriteCount);

    AssertEqual(false, registration.EnsureRegistered(executablePath));
    AssertEqual(1, store.WriteCount);
}

static void StartupRegistrationUpdatesStaleExecutablePath()
{
    var store = new FakeStartupCommandStore();
    store.Seed(StartupRegistration.EntryName, "\"C:\\Old\\TodoistRoulette.exe\"");
    var registration = new StartupRegistration(store);
    var executablePath = Path.Combine(Path.GetTempPath(), "Todoist Roulette", "TodoistRoulette.exe");

    AssertEqual(true, registration.EnsureRegistered(executablePath));
    AssertEqual(StartupRegistration.BuildCommand(executablePath), store.Read(StartupRegistration.EntryName));
    AssertEqual(1, store.WriteCount);
}

static void WindowsStartupCommandStoreWritesHkcuRunValue()
{
    if (!OperatingSystem.IsWindows())
    {
        return;
    }

    var entryName = "TodoistRouletteTest-" + Guid.NewGuid().ToString("N");
    var executablePath = Path.Combine(Path.GetTempPath(), "Todoist Roulette", "TodoistRoulette.exe");
    var store = new WindowsStartupCommandStore();
    var registration = new StartupRegistration(store, entryName);

    try
    {
        AssertEqual(true, registration.EnsureRegistered(executablePath));
        AssertEqual(StartupRegistration.BuildCommand(executablePath), store.Read(entryName));
        AssertEqual(false, registration.EnsureRegistered(executablePath));
    }
    finally
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupRegistration.RunKeyPath, writable: true);
        key?.DeleteValue(entryName, throwOnMissingValue: false);
    }
}

static void SingleInstanceGateAllowsOnlyOnePrimary()
{
    var name = "Local\\TodoistRouletteTest-" + Guid.NewGuid().ToString("N");

    var first = new SingleInstanceGate(name);
    try
    {
        AssertEqual(true, first.TryAcquire());
        AssertEqual(true, first.IsPrimaryInstance);

        // A competing acquisition from another thread (simulating a second process) must be denied while the
        // primary instance still holds the gate.
        AssertEqual(false, AcquireOnNewThread(name));
    }
    finally
    {
        first.Dispose();
    }

    // Once the primary instance releases the gate, the name is free for a new primary owner.
    AssertEqual(true, AcquireOnNewThread(name));
}

static bool AcquireOnNewThread(string name)
{
    var acquired = false;
    var thread = new Thread(() =>
    {
        using var gate = new SingleInstanceGate(name);
        acquired = gate.TryAcquire();
    });
    thread.IsBackground = true;
    thread.Start();
    thread.Join();
    return acquired;
}

static void DeepLinkIsBuiltCorrectly()
{
    AssertEqual("todoist://task?id=12345", TodoistDeepLinks.BuildTaskUri("12345"));
    AssertEqual("todoist://task?id=a%20b", TodoistDeepLinks.BuildTaskUri("a b"));
}

static void SettingsStoreProtectsToken()
{
    var path = Path.Combine(Path.GetTempPath(), "todoist-roulette-tests", Guid.NewGuid().ToString("N"), "settings.json");
    var store = new SettingsStore(new FakeProtector(), path);
    var settings = new AppSettings("secret-token", HotkeyGesture.Default);

    store.SaveAsync(settings).GetAwaiter().GetResult();
    var raw = File.ReadAllText(path);
    if (raw.Contains("secret-token", StringComparison.Ordinal))
    {
        throw new InvalidOperationException("Plaintext token was written to disk.");
    }

    var loaded = store.LoadAsync().GetAwaiter().GetResult();
    AssertEqual("secret-token", loaded.TodoistToken);
}

static void TodoistClientReadsApiV1PagedTaskResults()
{
    const string token = "correct-token";
    var handler = new QueueHandler(
        request =>
        {
            AssertAuthorization(request, token);
            AssertEqual("/api/v1/projects", request.RequestUri?.AbsolutePath);
            return Json(HttpStatusCode.OK, "{\"results\":[{\"id\":\"proj-1\",\"name\":\"Inbox\"}],\"next_cursor\":null}");
        },
        request =>
        {
            AssertAuthorization(request, token);
            AssertEqual("/api/v1/tasks", request.RequestUri?.AbsolutePath);
            AssertContains("limit=200", request.RequestUri?.Query ?? string.Empty);
            return Json(HttpStatusCode.OK, "{\"results\":[{\"id\":\"task-1\",\"content\":\"Read API\",\"responsible_uid\":\"me\",\"checked\":false,\"priority\":4,\"project_id\":\"proj-1\",\"due\":{\"date\":\"2026-04-26\"}}],\"next_cursor\":\"cursor-token\"}");
        },
        request =>
        {
            AssertAuthorization(request, token);
            AssertEqual("/api/v1/tasks", request.RequestUri?.AbsolutePath);
            AssertContains("limit=200", request.RequestUri?.Query ?? string.Empty);
            AssertContains("cursor=cursor-token", request.RequestUri?.Query ?? string.Empty);
            return Json(HttpStatusCode.OK, "{\"results\":[{\"id\":\"task-2\",\"content\":\"Ship fix\",\"assignee_id\":\"me\",\"is_completed\":false,\"due\":{\"datetime\":\"2026-04-27T09:00:00Z\"}}],\"next_cursor\":null}");
        },
        request =>
        {
            AssertAuthorization(request, token);
            AssertEqual("/api/v1/sync", request.RequestUri?.AbsolutePath);
            return Json(HttpStatusCode.OK, "{\"user\":{\"id\":\"me\"}}");
        });
    var client = new TodoistRestClient(new HttpClient(handler));

    var snapshot = client.GetSnapshotAsync(token).GetAwaiter().GetResult();

    AssertEqual(4, handler.RequestCount);
    AssertEqual("me", snapshot.CurrentUserId);
    AssertEqual(2, snapshot.Tasks.Count);
    AssertEqual("task-1", snapshot.Tasks[0].Id);
    AssertEqual("Read API", snapshot.Tasks[0].SafeTitle);
    AssertEqual(new DateOnly(2026, 4, 26), snapshot.Tasks[0].DueDate);
    AssertEqual("me", snapshot.Tasks[0].AssigneeId);
    AssertEqual(TodoistPriority.P1, snapshot.Tasks[0].Priority);
    AssertEqual("Inbox", snapshot.Tasks[0].ProjectName);
    AssertEqual("task-2", snapshot.Tasks[1].Id);
    AssertEqual(new DateOnly(2026, 4, 27), snapshot.Tasks[1].DueDate);
    AssertEqual(TodoistPriority.P4, snapshot.Tasks[1].Priority);
    AssertEqual(null, snapshot.Tasks[1].ProjectName);
}

static void TodoistClientAcceptsLegacyArrayTaskResponse()
{
    var handler = new QueueHandler(
        _ => Json(HttpStatusCode.OK, "[{\"id\":\"proj-1\",\"name\":\"Inbox\"}]"),
        request =>
        {
            AssertEqual("/api/v1/tasks", request.RequestUri?.AbsolutePath);
            return Json(HttpStatusCode.OK, "[{\"id\":\"task-1\",\"content\":\"Read API\",\"assignee_id\":null,\"is_completed\":false,\"due\":{\"date\":\"2026-04-26\"}}]");
        },
        _ => Json(HttpStatusCode.OK, "{\"user\":{\"id\":\"me\"}}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var snapshot = client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult();

    AssertEqual(3, handler.RequestCount);
    AssertEqual(1, snapshot.Tasks.Count);
    AssertEqual("task-1", snapshot.Tasks[0].Id);
    AssertEqual(null, snapshot.Tasks[0].AssigneeId);
}

static void TodoistClientKeepsTasksWhenUserSyncFails()
{
    var handler = new QueueHandler(
        _ => Json(HttpStatusCode.OK, "[{\"id\":\"proj-1\",\"name\":\"Inbox\"}]"),
        _ => Json(HttpStatusCode.OK, "[{\"id\":\"task-1\",\"content\":\"Read API\",\"assignee_id\":null,\"is_completed\":false,\"due\":{\"date\":\"2026-04-26\"}}]"),
        _ => Json(HttpStatusCode.InternalServerError, "{\"error\":\"temporary\"}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var snapshot = client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult();

    AssertEqual(3, handler.RequestCount);
    AssertEqual(null, snapshot.CurrentUserId);
    AssertEqual(1, snapshot.Tasks.Count);
    AssertEqual("task-1", snapshot.Tasks[0].Id);
}

static void TodoistClientKeepsTasksWhenProjectsFetchFails()
{
    // A failed /projects fetch degrades gracefully: tasks are intact with a null ProjectName,
    // mirroring the "keeps tasks when user sync fails" pattern.
    var handler = new QueueHandler(
        request =>
        {
            AssertEqual("/api/v1/projects", request.RequestUri?.AbsolutePath);
            return Json(HttpStatusCode.InternalServerError, "{\"error\":\"temporary\"}");
        },
        _ => Json(HttpStatusCode.OK, "[{\"id\":\"task-1\",\"content\":\"Read API\",\"assignee_id\":null,\"is_completed\":false,\"priority\":3,\"project_id\":\"proj-1\",\"due\":{\"date\":\"2026-04-26\"}}]"),
        _ => Json(HttpStatusCode.OK, "{\"user\":{\"id\":\"me\"}}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var snapshot = client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult();

    AssertEqual(3, handler.RequestCount);
    AssertEqual(1, snapshot.Tasks.Count);
    AssertEqual("task-1", snapshot.Tasks[0].Id);
    AssertEqual(null, snapshot.Tasks[0].ProjectName);
    AssertEqual(TodoistPriority.P2, snapshot.Tasks[0].Priority);
}

static void RussianDueLineFormatsFrozenStrings()
{
    var today = new DateOnly(2026, 6, 18);

    AssertEqual("Без даты", RussianFormatting.DescribeDue(null, today));
    AssertEqual("Сегодня", RussianFormatting.DescribeDue(today, today));
    AssertEqual("Завтра · 19 июн.", RussianFormatting.DescribeDue(today.AddDays(1), today));
    AssertEqual("Просрочено 2 дня · 16 июн.", RussianFormatting.DescribeDue(today.AddDays(-2), today));
    AssertEqual("Просрочено 1 день · 17 июн.", RussianFormatting.DescribeDue(today.AddDays(-1), today));
    AssertEqual("Просрочено 5 дней · 13 июн.", RussianFormatting.DescribeDue(today.AddDays(-5), today));
    // Future 2+ days → absolute short date only.
    AssertEqual("21 июн.", RussianFormatting.DescribeDue(today.AddDays(3), today));
}

static void RussianDayPluralizationHandlesBoundaries()
{
    AssertEqual("день", RussianFormatting.PluralizeDays(1));
    AssertEqual("дня", RussianFormatting.PluralizeDays(2));
    AssertEqual("дня", RussianFormatting.PluralizeDays(4));
    AssertEqual("дней", RussianFormatting.PluralizeDays(5));
    AssertEqual("дней", RussianFormatting.PluralizeDays(11));
    AssertEqual("дней", RussianFormatting.PluralizeDays(14));
    AssertEqual("день", RussianFormatting.PluralizeDays(21));
    AssertEqual("дня", RussianFormatting.PluralizeDays(22));
}

static void RussianTaskCountPluralizationHandlesBoundaries()
{
    AssertEqual("1 задача", RussianFormatting.TaskCount(1));
    AssertEqual("2 задачи", RussianFormatting.TaskCount(2));
    AssertEqual("4 задачи", RussianFormatting.TaskCount(4));
    AssertEqual("5 задач", RussianFormatting.TaskCount(5));
    AssertEqual("11 задач", RussianFormatting.TaskCount(11));
    AssertEqual("21 задача", RussianFormatting.TaskCount(21));
    AssertEqual("22 задачи", RussianFormatting.TaskCount(22));
}

static void EnglishDueLineFormatsFrozenStrings()
{
    var today = new DateOnly(2026, 6, 18);

    AssertEqual("No date", EnglishFormatting.DescribeDue(null, today));
    AssertEqual("Today", EnglishFormatting.DescribeDue(today, today));
    AssertEqual("Tomorrow · 19 Jun", EnglishFormatting.DescribeDue(today.AddDays(1), today));
    AssertEqual("Overdue by 2 days · 16 Jun", EnglishFormatting.DescribeDue(today.AddDays(-2), today));
    AssertEqual("Overdue by 1 day · 17 Jun", EnglishFormatting.DescribeDue(today.AddDays(-1), today));
    AssertEqual("Overdue by 5 days · 13 Jun", EnglishFormatting.DescribeDue(today.AddDays(-5), today));
    // Future 2+ days → absolute short date only.
    AssertEqual("21 Jun", EnglishFormatting.DescribeDue(today.AddDays(3), today));
}

static void EnglishDayPluralizationHandlesBoundaries()
{
    AssertEqual("day", EnglishFormatting.PluralizeDays(1));
    AssertEqual("days", EnglishFormatting.PluralizeDays(0));
    AssertEqual("days", EnglishFormatting.PluralizeDays(2));
    AssertEqual("days", EnglishFormatting.PluralizeDays(5));
    AssertEqual("days", EnglishFormatting.PluralizeDays(21));
}

static void EnglishTaskCountPluralizationHandlesBoundaries()
{
    AssertEqual("1 task", EnglishFormatting.TaskCount(1));
    AssertEqual("0 tasks", EnglishFormatting.TaskCount(0));
    AssertEqual("2 tasks", EnglishFormatting.TaskCount(2));
    AssertEqual("5 tasks", EnglishFormatting.TaskCount(5));
    AssertEqual("21 tasks", EnglishFormatting.TaskCount(21));
}

static void StringsDispatchFollowsActiveLanguage()
{
    var today = new DateOnly(2026, 6, 18);
    var original = Strings.Language;
    try
    {
        Strings.Language = AppLanguage.Russian;
        AssertEqual("Настройки", Strings.Settings);
        AssertEqual("Сегодня", Strings.DescribeDue(today, today));
        AssertEqual("1 задача", Strings.TaskCount(1));

        Strings.Language = AppLanguage.English;
        AssertEqual("Settings", Strings.Settings);
        AssertEqual("Today", Strings.DescribeDue(today, today));
        AssertEqual("1 task", Strings.TaskCount(1));
    }
    finally
    {
        Strings.Language = original;
    }
}

static void SettingsStoreRoundTripsEnglishLanguage()
{
    var path = Path.Combine(Path.GetTempPath(), "todoist-roulette-tests", Guid.NewGuid().ToString("N"), "settings.json");
    var store = new SettingsStore(new FakeProtector(), path);

    store.SaveAsync(new AppSettings(null, HotkeyGesture.Default) { Language = AppLanguage.English })
        .GetAwaiter().GetResult();
    var loaded = store.LoadAsync().GetAwaiter().GetResult();

    AssertEqual(AppLanguage.English, loaded.Language);
}

static void SettingsStoreDefaultsMissingLanguageToRussian()
{
    // A legacy settings file with no "Language" field must load as Russian (the historical default).
    var path = Path.Combine(Path.GetTempPath(), "todoist-roulette-tests", Guid.NewGuid().ToString("N"), "settings.json");
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, "{\"Hotkey\":\"Ctrl+Alt+R\"}");
    var store = new SettingsStore(new FakeProtector(), path);

    var loaded = store.LoadAsync().GetAwaiter().GetResult();

    AssertEqual(AppLanguage.Russian, loaded.Language);
}

static void PriorityStripeColorDecisionFollowsUrgencyRule()
{
    AssertEqual(StripeKind.None, AppThemeRules.StripeFor(hasTask: false, isOverdue: false));
    AssertEqual(StripeKind.Overdue, AppThemeRules.StripeFor(hasTask: true, isOverdue: true));
    AssertEqual(StripeKind.Overdue, AppThemeRules.StripeFor(hasTask: true, isOverdue: true));
    AssertEqual(StripeKind.Accent, AppThemeRules.StripeFor(hasTask: true, isOverdue: false));
    AssertEqual(StripeKind.Accent, AppThemeRules.StripeFor(hasTask: true, isOverdue: false));
}

static void AppsUseLightThemeDecisionMapsRegistryValue()
{
    AssertEqual(true, AppThemeRules.IsLightThemeFromRegistry(1));
    AssertEqual(false, AppThemeRules.IsLightThemeFromRegistry(0));
    AssertEqual(true, AppThemeRules.IsLightThemeFromRegistry(null));
}

static void MarkdownInlineParsesBoldLinksAndPlainText()
{
    var plain = MarkdownInline.Parse("just text");
    AssertEqual(1, plain.Count);
    AssertEqual("just text", plain[0].Text);
    AssertEqual(false, plain[0].Bold);
    AssertEqual(false, plain[0].IsLink);

    var bold = MarkdownInline.Parse("a **b** c");
    AssertEqual(3, bold.Count);
    AssertEqual("a ", bold[0].Text);
    AssertEqual(false, bold[0].Bold);
    AssertEqual("b", bold[1].Text);
    AssertEqual(true, bold[1].Bold);
    AssertEqual(" c", bold[2].Text);

    var link = MarkdownInline.Parse("see [docs](https://x.y) now");
    AssertEqual(3, link.Count);
    AssertEqual("see ", link[0].Text);
    AssertEqual("docs", link[1].Text);
    AssertEqual(true, link[1].IsLink);
    AssertEqual("https://x.y", link[1].Url);
    AssertEqual(" now", link[2].Text);
}

static void BlankTokenFailsWithoutHttpCalls()
{
    var handler = new QueueHandler(_ => Json(HttpStatusCode.OK, "[]"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var exception = AssertThrows<TodoistApiException>(() => client.GetSnapshotAsync("   ").GetAwaiter().GetResult());

    AssertEqual(TodoistApiFailureKind.Authentication, exception.Kind);
    AssertEqual(0, handler.RequestCount);
    AssertEqual(TodoistStatusRules.CheckToken, TodoistStatusRules.FromRefreshException(exception));
}

static void AuthFailuresMapToCheckToken()
{
    const string token = "do-not-leak-token";
    var handler = new QueueHandler(ErrorOnTasks(HttpStatusCode.Unauthorized, "{\"error\":\"unauthorized\"}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var exception = AssertThrows<TodoistApiException>(() => client.GetSnapshotAsync(token).GetAwaiter().GetResult());

    AssertEqual(TodoistApiFailureKind.Authentication, exception.Kind);
    AssertEqual(TodoistStatusRules.CheckToken, TodoistStatusRules.FromRefreshException(exception));
    AssertDoesNotContain(token, exception.Message);
}

static void ServerFailuresMapToUnavailable()
{
    var handler = new QueueHandler(ErrorOnTasks(HttpStatusCode.ServiceUnavailable, "{\"error\":\"busy\"}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var exception = AssertThrows<TodoistApiException>(() => client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult());

    AssertEqual(TodoistApiFailureKind.Unavailable, exception.Kind);
    AssertEqual(TodoistStatusRules.Unavailable, TodoistStatusRules.FromRefreshException(exception));
}

static void NetworkFailuresMapToUnavailable()
{
    var exception = new HttpRequestException("network offline");

    AssertEqual(TodoistStatusRules.Unavailable, TodoistStatusRules.FromRefreshException(exception));
}

static void TimeoutFailuresMapToUnavailable()
{
    var exception = new TaskCanceledException("request timed out");

    AssertEqual(TodoistStatusRules.Unavailable, TodoistStatusRules.FromRefreshException(exception));
}

static void MalformedResponsesMapToBadResponse()
{
    var handler = new QueueHandler(ErrorOnTasks(HttpStatusCode.OK, "not json"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var exception = AssertThrows<TodoistApiException>(() => client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult());

    AssertEqual(TodoistApiFailureKind.BadResponse, exception.Kind);
    AssertEqual(TodoistStatusRules.BadResponse, TodoistStatusRules.FromRefreshException(exception));
    AssertEqual("Формат Todoist изменился", TodoistStatusRules.BadResponse);
}

static void UnsupportedResponsesMapToBadResponse()
{
    var handler = new QueueHandler(ErrorOnTasks(HttpStatusCode.OK, "{\"items\":[]}"));
    var client = new TodoistRestClient(new HttpClient(handler));

    var exception = AssertThrows<TodoistApiException>(() => client.GetSnapshotAsync("correct-token").GetAwaiter().GetResult());

    AssertEqual(TodoistApiFailureKind.BadResponse, exception.Kind);
    AssertEqual(TodoistStatusRules.BadResponse, TodoistStatusRules.FromRefreshException(exception));
}

static void ZeroTaskCacheIsStable()
{
    AssertEqual(TodoistStatusRules.Syncing, TodoistStatusRules.EmptyCacheStatus(hasToken: true, hasLoadedSnapshot: false));
    AssertEqual(true, TodoistStatusRules.ShouldRefreshWhenEmptyCache(hasToken: true, hasLoadedSnapshot: false));
    AssertEqual(TodoistStatusRules.NoTasks, TodoistStatusRules.EmptyCacheStatus(hasToken: true, hasLoadedSnapshot: true));
    AssertEqual(false, TodoistStatusRules.ShouldRefreshWhenEmptyCache(hasToken: true, hasLoadedSnapshot: true));
    AssertEqual(TodoistStatusRules.NeedsToken, TodoistStatusRules.EmptyCacheStatus(hasToken: false, hasLoadedSnapshot: false));
    AssertEqual(false, TodoistStatusRules.ShouldRefreshWhenEmptyCache(hasToken: false, hasLoadedSnapshot: false));
}

static void TaskbarReactivationMinimizesVisibleForeground()
{
    AssertEqual(
        ReactivationAction.Minimize,
        TaskbarReactivation.Decide(isVisible: true, isMinimized: false, isForeground: true));
}

static void TaskbarReactivationSurfacesVisibleBackground()
{
    AssertEqual(
        ReactivationAction.Surface,
        TaskbarReactivation.Decide(isVisible: true, isMinimized: false, isForeground: false));
}

static void TaskbarReactivationSurfacesHiddenWindow()
{
    AssertEqual(
        ReactivationAction.Surface,
        TaskbarReactivation.Decide(isVisible: false, isMinimized: false, isForeground: true));
}

static void TaskbarReactivationSurfacesMinimizedWindow()
{
    AssertEqual(
        ReactivationAction.Surface,
        TaskbarReactivation.Decide(isVisible: true, isMinimized: true, isForeground: true));
}

static void StartupRegistrationRunKeyIsNotKeyboardLayoutKey()
{
    AssertEqual(@"Software\Microsoft\Windows\CurrentVersion\Run", StartupRegistration.RunKeyPath);
    if (StartupRegistration.RunKeyPath.Contains("Keyboard Layout", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException("Run key path must not reference a keyboard layout registry path.");
    }
}

static void BorderlessWindowStyleSetsMinimizeBox()
{
    var style = BorderlessWindowStyle.EnsureMinimizable(0);
    AssertEqual(BorderlessWindowStyle.WsMinimizeBox, style & BorderlessWindowStyle.WsMinimizeBox);
}

static void BorderlessWindowStyleIsIdempotent()
{
    foreach (var x in new[] { 0, 0x00020000, 0x00C00000, unchecked((int)0x80000000), 0x12345678 })
    {
        var once = BorderlessWindowStyle.EnsureMinimizable(x);
        AssertEqual(once, BorderlessWindowStyle.EnsureMinimizable(once));
    }
}

static void BorderlessWindowStylePreservesOtherBits()
{
    // 0x00C00000 = WS_CAPTION; the helper must not clear arbitrary pre-existing bits, only set WS_MINIMIZEBOX.
    var style = BorderlessWindowStyle.EnsureMinimizable(0x00C00000);
    AssertEqual(0x00C00000, style & 0x00C00000);
    AssertEqual(BorderlessWindowStyle.WsMinimizeBox, style & BorderlessWindowStyle.WsMinimizeBox);
}

static TodoistTaskItem Task(string id, DateOnly? dueDate, string? assignee)
{
    return new TodoistTaskItem(id, id, dueDate, assignee);
}

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"Expected '{expected}', got '{actual}'.");
    }
}

static TException AssertThrows<TException>(Action action)
    where TException : Exception
{
    try
    {
        action();
    }
    catch (TException exception)
    {
        return exception;
    }

    throw new InvalidOperationException($"Expected exception {typeof(TException).Name}.");
}

static void AssertDoesNotContain(string unexpected, string actual)
{
    if (actual.Contains(unexpected, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"Did not expect sensitive value in '{actual}'.");
    }
}

static void AssertContains(string expected, string actual)
{
    if (!actual.Contains(expected, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"Expected '{actual}' to contain '{expected}'.");
    }
}

static void AssertAuthorization(HttpRequestMessage request, string token)
{
    AssertEqual("Bearer", request.Headers.Authorization?.Scheme);
    AssertEqual(token, request.Headers.Authorization?.Parameter);
}

static HttpResponseMessage Json(HttpStatusCode statusCode, string json)
{
    return new HttpResponseMessage(statusCode)
    {
        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
    };
}

// Path-aware response: the /projects fetch always succeeds (empty), so the supplied error
// surfaces on the /tasks fetch where the snapshot path propagates it.
static Func<HttpRequestMessage, HttpResponseMessage> ErrorOnTasks(HttpStatusCode statusCode, string body)
{
    return request => request.RequestUri?.AbsolutePath == "/api/v1/projects"
        ? Json(HttpStatusCode.OK, "[]")
        : Json(statusCode, body);
}

internal sealed class QueueHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses;

    public QueueHandler(params Func<HttpRequestMessage, HttpResponseMessage>[] responses)
    {
        _responses = new Queue<Func<HttpRequestMessage, HttpResponseMessage>>(responses);
    }

    public int RequestCount { get; private set; }

    private Func<HttpRequestMessage, HttpResponseMessage>? _last;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;

        // When the queue is exhausted, keep serving the last response. This lets a single
        // path-aware lambda answer every endpoint (projects/tasks/sync) without callers having
        // to enumerate the exact request count up-front.
        if (_responses.Count > 0)
        {
            _last = _responses.Dequeue();
        }

        if (_last is null)
        {
            throw new InvalidOperationException("No fake response queued.");
        }

        return System.Threading.Tasks.Task.FromResult(_last(request));
    }
}

internal sealed class FakeStartupCommandStore : IStartupCommandStore
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public int WriteCount { get; private set; }

    public string? Read(string name)
    {
        return _values.TryGetValue(name, out var command) ? command : null;
    }

    public void Write(string name, string command)
    {
        _values[name] = command;
        WriteCount++;
    }

    public void Seed(string name, string command)
    {
        _values[name] = command;
    }
}

internal sealed class FakeProtector : ISecretProtector
{
    public string Protect(string plaintext)
    {
        return "protected:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plaintext));
    }

    public string Unprotect(string protectedValue)
    {
        const string prefix = "protected:";
        if (!protectedValue.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Unexpected protected value.");
        }

        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(protectedValue[prefix.Length..]));
    }
}
