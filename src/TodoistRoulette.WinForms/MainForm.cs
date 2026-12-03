using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TodoistRoulette.Core;
using TodoistRoulette.WinForms.Controls;

namespace TodoistRoulette.WinForms;

internal sealed class MainForm : Form
{
    private const int HotkeyId = 0x5452;
    private const int WmHotkey = 0x0312;
    private const int WmNcHitTest = 0x0084;
    private const int WmNcLButtonDown = 0x00A1;
    private const int WmSysCommand = 0x0112;
    private const int ScMaximize = 0xF030;
    private const int HtClient = 1;
    private const int HtCaption = 2;
    private const uint ModNoRepeat = 0x4000;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const string SyncGlyph = "\uE895";
    private const string SyncDoneGlyph = "\uE73E";

    private readonly SettingsStore _settingsStore;
    private readonly ITodoistClient _todoistClient;
    private readonly TaskSelector _taskSelector;
    private readonly StartupRegistration _startupRegistration;
    private readonly StatusLabel _statusLabel = new();
    private readonly Label _titleLabel = new();
    private readonly Label _footerCountLabel = new();
    private readonly RouletteMark _appMark = new();
    private readonly TaskCardView _cardView = new();
    private readonly NotifyIcon _notifyIcon;
    private readonly FluentButton _openButton = new() { Variant = FluentButtonVariant.Primary, IconGlyph = "\uE768" };
    private readonly FluentButton _nextButton = new() { Variant = FluentButtonVariant.Secondary, IconGlyph = "\uE893" };
    private readonly FluentButton _syncButton = new() { Variant = FluentButtonVariant.Secondary, IconGlyph = SyncGlyph };
    private readonly FluentButton _completeButton = new() { Variant = FluentButtonVariant.SuccessTonal, IconGlyph = "\uE73E" };
    private readonly FluentButton _settingsButton = new() { Variant = FluentButtonVariant.Ghost, IconGlyph = "\uE713" };
    private readonly FluentButton _minimizeButton = new() { Variant = FluentButtonVariant.Ghost, IconGlyph = "\uE921" };
    private readonly FluentButton _closeButton = new() { Variant = FluentButtonVariant.DangerGhost, IconGlyph = "\uE8BB" };
    private readonly ToolTip _toolTip = new();
    private ToolStripItem? _trayOpenItem;
    private ToolStripItem? _trayExitItem;
    private readonly object _cacheLock = new();
    private WindowsThemeWatcher? _themeWatcher;
    private bool _lastRefreshOk;

    private AppSettings _settings = AppSettings.Default;
    private IReadOnlyList<TodoistTaskItem> _cachedTasks = Array.Empty<TodoistTaskItem>();
    private string? _currentUserId;
    private TodoistTaskItem? _currentTask;
    private CancellationTokenSource? _refreshCts;
    private bool _hasLoadedSnapshot;
    private bool _allowExit;
    private bool _hotkeyRegistered;
    private bool _hotkeyBusy;
    private bool _dwmRoundingActive;
    private readonly System.Windows.Forms.Timer _syncSpinTimer = new() { Interval = 33 };
    private readonly System.Windows.Forms.Timer _syncDoneTimer = new() { Interval = 1200 };
    private float _syncIconAngle;
    private bool _syncIndicatorActive;

    public MainForm(SettingsStore settingsStore, ITodoistClient todoistClient, TaskSelector taskSelector, StartupRegistration startupRegistration)
    {
        _settingsStore = settingsStore;
        _todoistClient = todoistClient;
        _taskSelector = taskSelector;
        _startupRegistration = startupRegistration;

        Text = "Todoist Roulette";
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(AppTheme.ReferenceWindowWidth, AppTheme.ReferenceWindowHeight);
        // Width is pinned to the reference width; height grows to fit the task title.
        // Use a concrete max height (the whole virtual desktop) rather than 0 — a 0 here
        // makes Form's MaximumSize setter reconcile MinimumSize down to 0. The effective
        // per-screen cap is enforced at runtime in AdjustWindowToContent.
        var maxHeight = Math.Max(AppTheme.ReferenceWindowHeight, SystemInformation.VirtualScreen.Height);
        MinimumSize = new Size(AppTheme.ReferenceWindowWidth, AppTheme.ReferenceWindowHeight);
        MaximumSize = new Size(AppTheme.ReferenceWindowWidth, maxHeight);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        BackColor = AppTheme.Canvas;
        Font = AppTheme.BodyFont;
        Icon = ResourceLoader.LoadAppIcon();
        DoubleBuffered = true;

        _notifyIcon = BuildTrayIcon();
        BuildCompactUi();

        // Sync button feedback: the glyph spins while a refresh is in flight; on success it
        // briefly flashes a check mark so the completion is visible, not just the spin stop.
        _syncSpinTimer.Tick += (_, _) =>
        {
            _syncIconAngle = (_syncIconAngle + 9F) % 360F;
            _syncButton.IconRotationDegrees = _syncIconAngle;
            _syncButton.Invalidate();
        };
        _syncDoneTimer.Tick += (_, _) =>
        {
            _syncDoneTimer.Stop();
            if (!_syncIndicatorActive)
            {
                _syncButton.IconGlyph = SyncGlyph;
                _syncButton.Invalidate();
            }
        };

        // Apply the Windows app theme before the first layout/paint, then keep it in sync.
        _themeWatcher = new WindowsThemeWatcher(RepaintForTheme);
        _themeWatcher.ApplyCurrentTheme();
        BackColor = AppTheme.Canvas;

        ApplyResponsiveLayout();
        ApplyWindowRegion();

        Shown += MainForm_Shown;
        FormClosing += MainForm_FormClosing;
        Resize += MainForm_Resize;
        SizeChanged += (_, _) => ApplyWindowRegion();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.Style = BorderlessWindowStyle.EnsureMinimizable(cp.Style);
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int pref = DwmwcpRound;
            _dwmRoundingActive = DwmSetWindowAttribute(Handle, DwmwaWindowCornerPreference, ref pref, sizeof(int)) == 0;
        }
        catch
        {
            _dwmRoundingActive = false;
        }

        if (_dwmRoundingActive)
        {
            Region = null;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_dwmRoundingActive || WindowState == FormWindowState.Minimized || ClientSize.Width <= 1 || ClientSize.Height <= 1)
        {
            return;
        }

        using var border = AppTheme.RoundedRectangle(new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1), WindowState == FormWindowState.Maximized ? 0 : AppTheme.RadiusWindow);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawPath(pen, border);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmSysCommand && (m.WParam.ToInt32() & 0xFFF0) == ScMaximize)
        {
            return;
        }

        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            _ = RunHotkeyAsync();
            return;
        }

        if (m.Msg == SingleInstanceMessaging.ShowExistingInstanceMessage &&
            SingleInstanceMessaging.ShowExistingInstanceMessage != 0)
        {
            // A second launch (e.g. a pinned taskbar button click) asked the running instance to react.
            HandleReactivationRequest();
            return;
        }

        base.WndProc(ref m);

        // Fixed-size tool window: keep custom chrome draggable, but do not expose resize grips.
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var refreshCts = _refreshCts;
            _refreshCts = null;
            if (refreshCts is not null)
            {
                refreshCts.Cancel();
                refreshCts.Dispose();
            }

            UnregisterConfiguredHotkey();
            _notifyIcon.Dispose();
            _syncSpinTimer.Dispose();
            _syncDoneTimer.Dispose();
            _themeWatcher?.Dispose();
            _themeWatcher = null;
        }

        base.Dispose(disposing);
    }

    private void BuildCompactUi()
    {
        _appMark.ShowTile = false;
        _appMark.MouseDown += TitleBar_MouseDown;

        _titleLabel.AutoSize = false;
        _titleLabel.Text = "Todoist Roulette";
        _titleLabel.Font = AppTheme.TitleFont;
        _titleLabel.ForeColor = AppTheme.TextPrimary;
        _titleLabel.TextAlign = ContentAlignment.MiddleLeft;
        _titleLabel.BackColor = Color.Transparent;
        _titleLabel.UseMnemonic = false;
        _titleLabel.MouseDown += TitleBar_MouseDown;

        // Footer connection status lives on the right; StatusLabel renders the "● Online" dot.
        _statusLabel.Padding = Padding.Empty;
        _statusLabel.MinimumSize = new Size(0, 20);
        _statusLabel.Font = AppTheme.SecondaryTextFont;
        _statusLabel.Text = Strings.Offline;

        // Footer task count on the left.
        _footerCountLabel.AutoSize = false;
        _footerCountLabel.Font = AppTheme.SecondaryTextFont;
        _footerCountLabel.ForeColor = AppTheme.TextSecondary;
        _footerCountLabel.TextAlign = ContentAlignment.MiddleLeft;
        _footerCountLabel.BackColor = Color.Transparent;
        _footerCountLabel.UseMnemonic = false;
        _footerCountLabel.Text = string.Empty;

        _settingsButton.Size = new Size(28, 28);
        _settingsButton.Margin = Padding.Empty;
        _settingsButton.TabIndex = 0;
        _settingsButton.Click += SettingsButton_Click;

        ConfigureCompactWindowButton(_minimizeButton, (_, _) => WindowState = FormWindowState.Minimized);
        ConfigureCompactWindowButton(_closeButton, (_, _) => Close());

        // Action row: compact icon-only reroll (no text), tonal "Done", primary "Open".
        _nextButton.Font = AppTheme.SecondaryButtonFont;
        _nextButton.TabIndex = 1;
        _nextButton.Click += NextButton_Click;

        _syncButton.Font = AppTheme.SecondaryButtonFont;
        _syncButton.TabIndex = 2;
        _syncButton.Click += SyncButton_Click;

        _openButton.Font = AppTheme.ButtonFont;
        _openButton.TabIndex = 4;
        _openButton.Click += OpenButton_Click;

        _completeButton.Font = AppTheme.SecondaryButtonFont;
        _completeButton.TabIndex = 3;
        _completeButton.Visible = false;
        _completeButton.Click += CompleteButton_Click;

        // All localized text (labels, tooltips, accessible names, card empty state) is applied here
        // and re-applied whenever the language changes.
        ApplyLocalizedText();

        Controls.Add(_appMark);
        Controls.Add(_titleLabel);
        Controls.Add(_settingsButton);
        Controls.Add(_minimizeButton);
        Controls.Add(_closeButton);
        Controls.Add(_cardView);
        Controls.Add(_footerCountLabel);
        Controls.Add(_statusLabel);
        Controls.Add(_nextButton);
        Controls.Add(_syncButton);
        Controls.Add(_completeButton);
        Controls.Add(_openButton);
    }

    private static void ConfigureCompactWindowButton(FluentButton button, EventHandler click)
    {
        button.Size = new Size(28, 28);
        button.Margin = Padding.Empty;
        button.TabStop = false;
        button.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        button.Click += click;
    }

    // Applies every localized label, tooltip, accessible name, and tray entry in the active
    // language. Safe to call repeatedly: invoked once at build and again whenever the language
    // changes so the whole main window re-localizes without a restart.
    private void ApplyLocalizedText()
    {
        _settingsButton.AccessibleName = Strings.Settings;
        _toolTip.SetToolTip(_settingsButton, Strings.Settings);

        _minimizeButton.AccessibleName = Strings.Minimize;
        _closeButton.AccessibleName = Strings.Close;

        _nextButton.AccessibleName = Strings.FindAnotherTask;
        _toolTip.SetToolTip(_nextButton, Strings.FindAnotherTask);

        _syncButton.AccessibleName = Strings.SyncCache;
        _toolTip.SetToolTip(_syncButton, Strings.SyncCacheTooltip);

        _openButton.Text = Strings.Open;
        _openButton.AccessibleName = Strings.OpenTask;

        _completeButton.Text = Strings.Done;
        _completeButton.AccessibleName = Strings.Done;
        _toolTip.SetToolTip(_completeButton, Strings.MarkDone);

        if (_trayOpenItem is not null)
        {
            _trayOpenItem.Text = Strings.Open;
        }

        if (_trayExitItem is not null)
        {
            _trayExitItem.Text = Strings.TrayClose;
        }

        // The card empty-state caption is language-specific; refresh it when no task is shown.
        if (_currentTask is null)
        {
            _cardView.SetEmpty(string.IsNullOrWhiteSpace(_settings.TodoistToken) ? Strings.AddToken : Strings.PreparingList);
        }
    }

    private NotifyIcon BuildTrayIcon()
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new FluentMenuRenderer(),
            Font = AppTheme.BodyFont,
            BackColor = AppTheme.Surface,
            ForeColor = AppTheme.TextPrimary,
            ShowImageMargin = false,
            DropShadowEnabled = false,
            Padding = new Padding(4)
        };
        _trayOpenItem = menu.Items.Add(Strings.Open, null, (_, _) => ShowFromTray());
        _trayExitItem = menu.Items.Add(Strings.TrayClose, null, (_, _) =>
        {
            _allowExit = true;
            Close();
        });

        static void ApplyRoundedRegion(ContextMenuStrip strip)
        {
            var path = AppTheme.RoundedRectangle(
                new Rectangle(0, 0, strip.Width - 1, strip.Height - 1),
                AppTheme.RadiusMedium);
            var old = strip.Region;
            strip.Region = new Region(path);
            old?.Dispose();
        }

        menu.Opening += (s, _) => ApplyRoundedRegion((ContextMenuStrip)s!);
        menu.Resize += (s, _) => ApplyRoundedRegion((ContextMenuStrip)s!);

        var trayIcon = new NotifyIcon
        {
            Icon = ResourceLoader.LoadTrayIcon(),
            Text = "Todoist Roulette",
            Visible = true,
            ContextMenuStrip = menu
        };
        trayIcon.DoubleClick += (_, _) => ShowFromTray();
        return trayIcon;
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        if (LocalCodeSigningSetup.PromptAndStartIfNeeded(this))
        {
            _allowExit = true;
            Close();
            return;
        }

        EnsureStartupRegistration();
        _settings = await _settingsStore.LoadAsync();
        Strings.Language = _settings.Language;
        ApplyLocalizedText();
        await RegisterConfiguredHotkeyAsync();
        RefreshLabels();
        RefreshTasksInBackground();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_allowExit || e.CloseReason == CloseReason.WindowsShutDown)
        {
            return;
        }

        e.Cancel = true;
        HideToTray();
    }

    private void HandleReactivationRequest()
    {
        var action = TaskbarReactivation.Decide(
            isVisible: Visible,
            isMinimized: WindowState == FormWindowState.Minimized,
            isForeground: IsForegroundWindow());

        if (action == ReactivationAction.Minimize)
        {
            HideToTray();
        }
        else
        {
            ShowFromTray();
        }
    }

    private bool IsForegroundWindow() => IsHandleCreated && GetForegroundWindow() == Handle;

    private void HideToTray()
    {
        Hide();
        WindowState = FormWindowState.Minimized;
    }

    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Maximized)
        {
            BeginInvoke(() =>
            {
                WindowState = FormWindowState.Normal;
                Size = new Size(AppTheme.ReferenceWindowWidth, AppTheme.ReferenceWindowHeight);
            });
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
            ApplyWindowRegion();
            return;
        }

        ApplyResponsiveLayout();
    }

    private async void SettingsButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new SettingsDialog(_settings, _todoistClient);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            // The dialog may have live-previewed a different language; restore the saved one.
            Strings.Language = _settings.Language;
            ApplyLocalizedText();
            RefreshLabels();
            return;
        }

        var tokenChanged = dialog.TodoistToken != _settings.TodoistToken;
        _settings = new AppSettings(dialog.TodoistToken, dialog.Hotkey) { Language = dialog.SelectedLanguage };
        Strings.Language = _settings.Language;
        await _settingsStore.SaveAsync(_settings);
        ApplyLocalizedText();
        await RegisterConfiguredHotkeyAsync();
        RefreshLabels();
        if (tokenChanged)
        {
            ResetSnapshot();
            RefreshTasksInBackground();
        }
    }

    private async void NextButton_Click(object? sender, EventArgs e)
    {
        await PickNextAsync(openImmediately: false);
    }

    private void SyncButton_Click(object? sender, EventArgs e)
    {
        if (_syncIndicatorActive)
        {
            return;
        }

        StartSyncIndicator();
        RefreshTasksInBackground();
    }

    private void StartSyncIndicator()
    {
        _syncIndicatorActive = true;
        _syncDoneTimer.Stop();
        _syncButton.Enabled = false;
        _syncButton.IconGlyph = SyncGlyph;
        _syncButton.IconRotationDegrees = _syncIconAngle = 0F;
        _syncButton.Invalidate();
        _syncSpinTimer.Start();
        ShowSyncingStatus();
    }

    private void StopSyncIndicator(bool succeeded)
    {
        if (!_syncIndicatorActive)
        {
            return;
        }

        _syncIndicatorActive = false;
        _syncSpinTimer.Stop();
        _syncButton.Enabled = true;
        _syncButton.IconRotationDegrees = 0F;
        _syncButton.IconGlyph = succeeded ? SyncDoneGlyph : SyncGlyph;
        _syncButton.Invalidate();
        if (succeeded)
        {
            _syncDoneTimer.Start();
        }
    }

    private void ShowSyncingStatus()
    {
        _statusLabel.IsOpen = false;
        _statusLabel.Text = Strings.Syncing;
        _statusLabel.Invalidate();
        if (IsHandleCreated && WindowState == FormWindowState.Normal)
        {
            ApplyResponsiveLayout();
        }
    }

    private async void OpenButton_Click(object? sender, EventArgs e)
    {
        if (_currentTask is null)
        {
            await PickNextAsync(openImmediately: true);
            return;
        }

        OpenCurrentTask();
    }

    private async void CompleteButton_Click(object? sender, EventArgs e)
    {
        if (_currentTask is null)
        {
            return;
        }

        var taskId = _currentTask.Id;
        var token = _settings.TodoistToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        _completeButton.Enabled = false;

        try
        {
            await _todoistClient.CompleteTaskAsync(token, taskId);

            lock (_cacheLock)
            {
                _cachedTasks = _cachedTasks.Where(t => t.Id != taskId).ToArray();
            }

            _currentTask = null;
            await PickNextAsync(openImmediately: false);
            SetStatus(ConnectionSignal.Online);
            RefreshTasksInBackground();
        }
        catch (Exception ex) when (ex is TodoistApiException or HttpRequestException or TaskCanceledException)
        {
            SetStatus(ConnectionSignal.Offline);
        }
        finally
        {
            _completeButton.Enabled = true;
        }
    }

    private async Task RunHotkeyAsync()
    {
        if (_hotkeyBusy)
        {
            return;
        }

        try
        {
            _hotkeyBusy = true;
            await PickNextAsync(openImmediately: true);
        }
        finally
        {
            _hotkeyBusy = false;
        }
    }

    private Task PickNextAsync(bool openImmediately)
    {
        IReadOnlyList<TodoistTaskItem> tasks;
        string? userId;
        bool hasLoadedSnapshot;

        lock (_cacheLock)
        {
            tasks = _cachedTasks;
            userId = _currentUserId;
            hasLoadedSnapshot = _hasLoadedSnapshot;
        }

        if (tasks.Count == 0)
        {
            var hasToken = !string.IsNullOrWhiteSpace(_settings.TodoistToken);
            SetStatus(hasToken ? ConnectionSignal.Neutral : ConnectionSignal.Offline);
            if (TodoistStatusRules.ShouldRefreshWhenEmptyCache(hasToken, hasLoadedSnapshot))
            {
                RefreshTasksInBackground();
            }

            return Task.CompletedTask;
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var selected = _taskSelector.PickNext(tasks, userId, today);
        if (selected is null)
        {
            SetStatus(ConnectionSignal.Neutral);
            return Task.CompletedTask;
        }

        _currentTask = selected;
        RefreshLabels();

        if (openImmediately)
        {
            OpenCurrentTask();
        }

        return Task.CompletedTask;
    }

    private void RefreshTasksInBackground()
    {
        if (string.IsNullOrWhiteSpace(_settings.TodoistToken))
        {
            SetStatus(ConnectionSignal.Offline);
            return;
        }

        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = new CancellationTokenSource();
        var token = _settings.TodoistToken;
        var cancellationToken = _refreshCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                var snapshot = await _todoistClient.GetSnapshotAsync(token, cancellationToken);
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                lock (_cacheLock)
                {
                    _cachedTasks = snapshot.Tasks;
                    _currentUserId = snapshot.CurrentUserId;
                    _hasLoadedSnapshot = true;
                }

                OnUi(() =>
                {
                    // The most recent refresh succeeded → connection is online.
                    _lastRefreshOk = true;
                    // Fresh cache → fresh skip progression: pick from the top of the ladder again.
                    _taskSelector.Reset();
                    // The task on screen may have been edited in Todoist (due date, assignee,
                    // completion) or deleted, so it must be re-evaluated against the new cache.
                    ReconcileCurrentTaskWithCache();

                    UpdateFooter();
                    StopSyncIndicator(succeeded: true);
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Superseded by a newer refresh; that one settles the sync indicator instead.
            }
            catch (Exception ex) when (ex is TodoistApiException or HttpRequestException or TaskCanceledException)
            {
                OnUi(() =>
                {
                    _lastRefreshOk = false;
                    SetStatus(ConnectionSignal.Offline);
                    StopSyncIndicator(succeeded: false);
                });
            }
        }, cancellationToken);
    }

    // A successful sync can change the card's fate: the task may have been edited (a new due
    // date, another assignee, completed elsewhere) or removed. Keeping the old record made the
    // roulette keep offering a task whose date was changed in Todoist until the app restarted.
    private void ReconcileCurrentTaskWithCache()
    {
        IReadOnlyList<TodoistTaskItem> tasks;
        string? userId;
        lock (_cacheLock)
        {
            tasks = _cachedTasks;
            userId = _currentUserId;
        }

        var current = _currentTask;
        if (current is null)
        {
            _ = PickNextAsync(openImmediately: false);
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var fresh = tasks.FirstOrDefault(task =>
            string.Equals(task.Id, current.Id, StringComparison.Ordinal));

        if (fresh is not null && !fresh.IsCompleted &&
            _taskSelector.IsInTopBucket(fresh, tasks, userId, today))
        {
            // Same offer, refreshed data: the title, priority or due date changed, so the card
            // is redrawn from the snapshot instead of keeping the stale record.
            _currentTask = fresh;
            RefreshLabels();
            return;
        }

        // The task is gone or no longer belongs to the bucket the ladder serves next — drop it
        // and deal a new card from the refreshed cache.
        _currentTask = null;
        RefreshLabels();
        _ = PickNextAsync(openImmediately: false);
    }

    private void ResetSnapshot()
    {
        lock (_cacheLock)
        {
            _cachedTasks = Array.Empty<TodoistTaskItem>();
            _currentUserId = null;
            _hasLoadedSnapshot = false;
        }

        _currentTask = null;
    }

    private void RefreshLabels()
    {
        _completeButton.Visible = _currentTask is not null;

        if (_currentTask is null)
        {
            _cardView.SetEmpty(string.IsNullOrWhiteSpace(_settings.TodoistToken) ? Strings.AddToken : Strings.PreparingList);
            UpdateFooter();
            AdjustWindowToContent();
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var due = Strings.DescribeDue(_currentTask.DueDate, today);
        _cardView.SetTask(_currentTask, due, IsOverdue(_currentTask.DueDate));
        UpdateFooter();
        AdjustWindowToContent();
    }

    private void UpdateFooter()
    {
        int count;
        lock (_cacheLock)
        {
            count = _cachedTasks.Count;
        }

        _footerCountLabel.Text = count > 0 ? Strings.TaskCount(count) : string.Empty;
        _footerCountLabel.ForeColor = AppTheme.TextSecondary;

        // Connection status: online when the last refresh succeeded, offline otherwise.
        _statusLabel.IsOpen = _lastRefreshOk;
        _statusLabel.Text = _lastRefreshOk ? Strings.Online : Strings.Offline;
        _statusLabel.Invalidate();

        // The footer width depends on the new strings; re-place count/status.
        if (IsHandleCreated && WindowState == FormWindowState.Normal)
        {
            ApplyResponsiveLayout();
        }
    }

    private static bool IsOverdue(DateOnly? dueDate)
    {
        return dueDate is not null && dueDate < DateOnly.FromDateTime(DateTime.Now);
    }

    private void OpenCurrentTask()
    {
        if (_currentTask is null)
        {
            SetStatus(ConnectionSignal.Neutral);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = TodoistDeepLinks.BuildTaskUri(_currentTask.Id),
                UseShellExecute = true
            });
            SetStatus(ConnectionSignal.Online);
        }
        catch (Win32Exception)
        {
            SetStatus(ConnectionSignal.Offline);
        }
        catch (InvalidOperationException)
        {
            SetStatus(ConnectionSignal.Offline);
        }
    }

    private void EnsureStartupRegistration()
    {
        try
        {
            _startupRegistration.EnsureRegistered(Application.ExecutablePath);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException or IOException)
        {
            Debug.WriteLine($"Unable to register Windows startup entry: {ex.Message}");
        }
    }

    private async Task RegisterConfiguredHotkeyAsync()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        UnregisterConfiguredHotkey();

        if (TryRegisterHotkey(_settings.Hotkey))
        {
            _hotkeyRegistered = true;
            return;
        }

        var fallback = DefaultHotkeySelector.PickFallbackForFailedHotkey(_settings.Hotkey, TryRegisterHotkey);
        if (fallback is not null)
        {
            _hotkeyRegistered = true;
            if (fallback != _settings.Hotkey)
            {
                _settings = _settings with { Hotkey = fallback };
                await _settingsStore.SaveAsync(_settings);
                RefreshLabels();
            }

            return;
        }

        SetStatus(ConnectionSignal.Offline);
    }

    private bool TryRegisterHotkey(HotkeyGesture gesture)
    {
        var modifiers = (uint)gesture.Modifiers | ModNoRepeat;
        return RegisterHotKey(Handle, HotkeyId, modifiers, (uint)gesture.VirtualKeyCode);
    }

    private void UnregisterConfiguredHotkey()
    {
        if (_hotkeyRegistered && IsHandleCreated)
        {
            UnregisterHotKey(Handle, HotkeyId);
            _hotkeyRegistered = false;
        }
    }

    // Connection signal for the footer indicator. The Direction E layout no longer shows a status
    // string — only task count + an online/offline dot — so callers signal intent rather than
    // passing a (previously Russian) display string.
    private enum ConnectionSignal
    {
        Online,
        Offline,

        /// <summary>No connectivity change; just refresh the footer.</summary>
        Neutral
    }

    private void SetStatus(ConnectionSignal signal)
    {
        if (signal == ConnectionSignal.Offline)
        {
            _lastRefreshOk = false;
        }
        else if (signal == ConnectionSignal.Online)
        {
            _lastRefreshOk = true;
        }

        UpdateFooter();
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void OnUi(Action action)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(action);
            return;
        }

        action();
    }

    private void TitleBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
    }

    // Called when the Windows app theme changes at runtime: re-read theme colors into the form
    // chrome and force every owner-drawn child to repaint (they read AppTheme on paint).
    private void RepaintForTheme()
    {
        OnUi(() =>
        {
            BackColor = AppTheme.Canvas;
            _titleLabel.ForeColor = AppTheme.TextPrimary;
            _footerCountLabel.ForeColor = AppTheme.TextSecondary;
            RepaintAll(this);
            Invalidate(true);
        });
    }

    private static void RepaintAll(Control root)
    {
        root.Invalidate(true);
        foreach (Control child in root.Controls)
        {
            RepaintAll(child);
        }
    }

    private const int FooterHeight = 20;

    private void ApplyResponsiveLayout()
    {
        var pad = AppTheme.WindowPadding;
        var clientWidth = ClientSize.Width;
        var clientHeight = ClientSize.Height;
        var top = pad;
        var topControlY = top + 2;

        _appMark.SetBounds(pad, top + 4, AppTheme.ReferenceTitleIconSize, AppTheme.ReferenceTitleIconSize);
        _titleLabel.SetBounds(_appMark.Right + AppTheme.Space1, top, 160, AppTheme.TopBarHeight);

        var windowButtonSize = 28;
        var right = clientWidth - pad;
        _closeButton.SetBounds(right - windowButtonSize, topControlY, windowButtonSize, windowButtonSize);
        right -= windowButtonSize + AppTheme.Space1;
        _minimizeButton.SetBounds(right - windowButtonSize, topControlY, windowButtonSize, windowButtonSize);
        right -= windowButtonSize + AppTheme.Space1;
        _settingsButton.SetBounds(right - windowButtonSize, topControlY, windowButtonSize, windowButtonSize);

        // Footer (count left, connection status right) sits at the very bottom.
        var footerY = clientHeight - pad - FooterHeight + 4;
        var statusSize = _statusLabel.GetStatusPreferredSize();
        _statusLabel.SetBounds(clientWidth - pad - statusSize.Width, footerY, statusSize.Width, FooterHeight);
        _footerCountLabel.SetBounds(pad, footerY, Math.Max(0, _statusLabel.Left - pad - AppTheme.Space1), FooterHeight);

        // Action row above the footer: compact icon-only reroll + tonal "Done" + primary "Open".
        var buttonTop = footerY - AppTheme.Space1 - AppTheme.ReferenceButtonHeight;
        var rerollWidth = AppTheme.ReferenceButtonHeight; // icon-only square
        var completeWidth = _completeButton.Visible ? Math.Max(108, MeasureLabelButtonWidth(_completeButton)) : 0;
        var openWidth = Math.Max(108, MeasureLabelButtonWidth(_openButton));

        var rowRight = clientWidth - pad;
        _openButton.SetBounds(rowRight - openWidth, buttonTop, openWidth, AppTheme.ReferenceButtonHeight);
        rowRight -= openWidth + AppTheme.Space1;
        if (_completeButton.Visible)
        {
            _completeButton.SetBounds(rowRight - completeWidth, buttonTop, completeWidth, AppTheme.ReferenceButtonHeight);
            rowRight -= completeWidth + AppTheme.Space1;
        }

        _nextButton.SetBounds(pad, buttonTop, rerollWidth, AppTheme.ReferenceButtonHeight);
        _syncButton.SetBounds(_nextButton.Right + AppTheme.Space1, buttonTop, rerollWidth, AppTheme.ReferenceButtonHeight);

        // Card fills between the top bar and the action row.
        var cardY = pad + AppTheme.TopBarHeight + AppTheme.Space1;
        var cardWidth = Math.Max(0, clientWidth - pad * 2);
        var cardHeight = Math.Max(0, buttonTop - AppTheme.Space1 - cardY);
        _cardView.SetBounds(pad, cardY, cardWidth, cardHeight);
    }

    // Width needed for a labeled FluentButton to show its icon + a Space1 gap + the full-size
    // label, plus the button's chrome inset (OnPaint -2 each side, then ButtonContentPadding each
    // side). A small slack keeps the icon-text gap from collapsing on measurement rounding.
    private static int MeasureLabelButtonWidth(FluentButton button)
    {
        var textWidth = TextRenderer.MeasureText(
            button.Text, button.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
        var chrome = (2 + AppTheme.ButtonContentPadding) * 2 + AppTheme.ReferenceIconSize + AppTheme.Space1;
        return textWidth + chrome + 2;
    }

    private void AdjustWindowToContent()
    {
        if (!IsHandleCreated || WindowState != FormWindowState.Normal)
        {
            return;
        }

        var pad = AppTheme.WindowPadding;
        var cardWidth = AppTheme.ReferenceWindowWidth - pad * 2;

        // Card content height: meta row + title (wrapped) + due line + inner padding.
        var titleHeight = Math.Max(48, _cardView.GetPreferredTitleHeight(cardWidth));
        var cardContent = AppTheme.Space2 * 2 + 22 + AppTheme.Space1 + titleHeight + AppTheme.Space1 + 20;
        var cardHeight = Math.Max(AppTheme.MinimumCardHeight, cardContent);

        var cardY = pad + AppTheme.TopBarHeight + AppTheme.Space1;
        var desiredHeight = cardY + cardHeight + AppTheme.Space1 + AppTheme.ReferenceButtonHeight + AppTheme.Space1 + FooterHeight + pad;
        desiredHeight = Math.Clamp(desiredHeight, AppTheme.ReferenceWindowHeight, MaxWindowHeight());

        if (ClientSize.Height != desiredHeight)
        {
            ClientSize = new Size(AppTheme.ReferenceWindowWidth, desiredHeight);
            KeepOnScreen();
        }

        ApplyResponsiveLayout();
        ApplyWindowRegion();
    }

    private int MaxWindowHeight()
    {
        var working = Screen.FromControl(this).WorkingArea;
        return Math.Max(AppTheme.ReferenceWindowHeight, working.Height - 80);
    }

    private void KeepOnScreen()
    {
        var working = Screen.FromControl(this).WorkingArea;
        if (Bottom > working.Bottom)
        {
            Top = Math.Max(working.Top, working.Bottom - Height);
        }
    }

    private void ApplyWindowRegion()
    {
        if (_dwmRoundingActive)
        {
            return;
        }

        Region?.Dispose();
        if (WindowState == FormWindowState.Maximized ||
            WindowState == FormWindowState.Minimized ||
            ClientSize.Width <= 1 ||
            ClientSize.Height <= 1)
        {
            Region = null;
            return;
        }

        using var path = AppTheme.RoundedRectangle(ClientRectangle, AppTheme.RadiusWindow);
        Region = new Region(path);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int pvAttribute, int cbAttribute);
}
