using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using TodoistRoulette.Core;
using TodoistRoulette.WinForms.Controls;

namespace TodoistRoulette.WinForms;

internal sealed class SettingsDialog : Form
{
    private const int WmNcLButtonDown = 0x00A1;
    private const int HtCaption = 2;
    private const int FooterTop = 276;
    private const string DeveloperUrl = "https://app.todoist.com/app/settings/integrations/developer";

    private readonly TextBox _tokenBox = new();
    private readonly TextBox _hotkeyBox = new();
    private readonly FluentButton _closeButton = new() { Variant = FluentButtonVariant.Ghost, IconGlyph = "\uE8BB" };
    private readonly FluentButton _tokenPeekButton = new() { Variant = FluentButtonVariant.Ghost, IconGlyph = "\uE890" };
    private readonly FluentButton _hotkeyClearButton = new() { Variant = FluentButtonVariant.Ghost, IconGlyph = "\uE711" };
    private readonly FluentButton _hotkeyChangeButton = new() { Variant = FluentButtonVariant.Secondary };
    private readonly FluentButton _saveButton = new() { Variant = FluentButtonVariant.Primary, IconGlyph = "\uE74E" };
    private readonly FluentButton _cancelButton = new() { Variant = FluentButtonVariant.Secondary };
    private readonly FluentButton _tokenCheckButton = new() { Variant = FluentButtonVariant.Secondary };
    private readonly FluentButton _languageRuButton = new();
    private readonly FluentButton _languageEnButton = new();
    private readonly LinkLabel _tokenHelpLink = new();
    private readonly Label _inlineMessage = new();
    private readonly Label _titleLabel = new();
    private readonly Label _tokenTitleLabel = new();
    private readonly Label _hotkeyTitleLabel = new();
    private readonly Label _languageTitleLabel = new();
    private readonly ITodoistClient? _todoistClient;
    private HotkeyGesture _hotkey;
    private AppLanguage _selectedLanguage;

    public SettingsDialog(AppSettings settings, ITodoistClient? todoistClient = null)
    {
        _hotkey = settings.Hotkey;
        TodoistToken = settings.TodoistToken;
        _todoistClient = todoistClient;
        _selectedLanguage = settings.Language;
        // The dialog renders in the persisted language and live-previews any switch the user makes.
        Strings.Language = settings.Language;

        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(AppTheme.SettingsDialogWidth, AppTheme.SettingsDialogHeight);
        MinimumSize = Size;
        MaximumSize = Size;
        BackColor = AppTheme.Canvas;
        Font = AppTheme.BodyFont;
        Icon = ResourceLoader.LoadAppIcon();
        DoubleBuffered = true;

        BuildUi(settings);
        ApplyWindowRegion();

        SizeChanged += (_, _) => ApplyWindowRegion();
    }

    public string? TodoistToken { get; private set; }

    public HotkeyGesture Hotkey => _hotkey;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ClientSize.Width <= 1 || ClientSize.Height <= 1)
        {
            return;
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var border = AppTheme.RoundedRectangle(new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1), AppTheme.RadiusWindow);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawPath(pen, border);

        using var divider = new Pen(Color.FromArgb(190, AppTheme.Border));
        e.Graphics.DrawLine(divider, 0, FooterTop, ClientSize.Width, FooterTop);
    }

    private void BuildUi(AppSettings settings)
    {
        var appMark = new RouletteMark
        {
            ShowTile = true,
            Bounds = new Rectangle(22, 12, AppTheme.SettingsDialogIconSize, AppTheme.SettingsDialogIconSize)
        };
        appMark.MouseDown += TitleBar_MouseDown;

        _titleLabel.AutoSize = false;
        _titleLabel.Font = AppTheme.DialogTitleFont;
        _titleLabel.ForeColor = AppTheme.TextPrimary;
        _titleLabel.BackColor = Color.Transparent;
        _titleLabel.TextAlign = ContentAlignment.MiddleLeft;
        _titleLabel.Bounds = new Rectangle(54, 10, 220, 28);
        _titleLabel.MouseDown += TitleBar_MouseDown;

        _closeButton.SetBounds(316, 8, 32, 32);
        _closeButton.TabIndex = 5;
        _closeButton.Click += (_, _) => DialogResult = DialogResult.Cancel;

        var tokenIcon = new IconTile("\uE8D7") { Bounds = new Rectangle(24, 58, AppTheme.SettingsDialogIconSize, AppTheme.SettingsDialogIconSize) };
        ConfigureSectionLabel(_tokenTitleLabel, new Rectangle(80, 48, 268, 20));
        var tokenField = new RoundedFieldPanel { Bounds = new Rectangle(80, 72, 268, AppTheme.SettingsDialogFieldHeight) };
        // Link-styled help that opens the Todoist Developer token page.
        _tokenHelpLink.Text = "Todoist → Developer";
        _tokenHelpLink.AutoSize = false;
        _tokenHelpLink.Font = AppTheme.DialogHelpFont;
        _tokenHelpLink.BackColor = Color.Transparent;
        _tokenHelpLink.LinkColor = AppTheme.Accent;
        _tokenHelpLink.ActiveLinkColor = AppTheme.AccentPressed;
        _tokenHelpLink.VisitedLinkColor = AppTheme.Accent;
        _tokenHelpLink.LinkBehavior = LinkBehavior.HoverUnderline;
        _tokenHelpLink.TextAlign = ContentAlignment.MiddleLeft;
        _tokenHelpLink.Bounds = new Rectangle(80, 106, 160, 16);
        _tokenHelpLink.Click += (_, _) => OpenDeveloperPage();

        // Token check with an inline result (no MessageBox).
        _tokenCheckButton.Font = new Font("Segoe UI Medium", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
        _tokenCheckButton.SetBounds(262, 102, 86, 24);
        _tokenCheckButton.Click += TokenCheckButton_Click;

        ConfigureTextBox(_tokenBox, settings.TodoistToken ?? string.Empty);
        _tokenBox.UseSystemPasswordChar = true;
        _tokenBox.SetBounds(8, 7, 220, 18);
        _tokenPeekButton.SetBounds(236, 4, 28, 24);
        _tokenPeekButton.Click += (_, _) =>
        {
            _tokenBox.UseSystemPasswordChar = !_tokenBox.UseSystemPasswordChar;
            _tokenPeekButton.IconGlyph = _tokenBox.UseSystemPasswordChar ? "\uE890" : "\uED1A";
            _tokenBox.Focus();
        };
        tokenField.Controls.Add(_tokenBox);
        tokenField.Controls.Add(_tokenPeekButton);

        var sectionDivider = new Panel
        {
            BackColor = AppTheme.Border,
            Bounds = new Rectangle(24, 134, 324, 1)
        };

        var hotkeyIcon = new IconTile("\uE765") { Bounds = new Rectangle(24, 152, AppTheme.SettingsDialogIconSize, AppTheme.SettingsDialogIconSize) };
        ConfigureSectionLabel(_hotkeyTitleLabel, new Rectangle(80, 142, 268, 20));
        var hotkeyField = new RoundedFieldPanel { Bounds = new Rectangle(80, 164, 268, AppTheme.SettingsDialogFieldHeight) };
        ConfigureTextBox(_hotkeyBox, settings.Hotkey.ToString());
        _hotkeyBox.ReadOnly = true;
        _hotkeyBox.SetBounds(8, 7, 136, 18);
        _hotkeyBox.KeyDown += HotkeyBox_KeyDown;
        _hotkeyBox.GotFocus += (_, _) => _hotkeyBox.SelectAll();

        // X-clear button inside the hotkey field empties it.
        _hotkeyClearButton.SetBounds(150, 4, 28, 24);
        _hotkeyClearButton.Click += (_, _) =>
        {
            _hotkeyBox.Text = string.Empty;
            ClearInlineMessage();
            _hotkeyBox.Focus();
        };

        _hotkeyChangeButton.Font = new Font("Segoe UI Medium", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
        _hotkeyChangeButton.SetBounds(184, 4, 78, 24);
        _hotkeyChangeButton.TabIndex = 2;
        _hotkeyChangeButton.Click += (_, _) =>
        {
            _hotkeyBox.Focus();
            _hotkeyBox.SelectAll();
        };
        hotkeyField.Controls.Add(_hotkeyBox);
        hotkeyField.Controls.Add(_hotkeyClearButton);
        hotkeyField.Controls.Add(_hotkeyChangeButton);

        var languageDivider = new Panel
        {
            BackColor = AppTheme.Border,
            Bounds = new Rectangle(24, 204, 324, 1)
        };

        // Language section: a globe-marked header + a two-option segmented switch built from the
        // same FluentButton primitives as the rest of the app (selected = accent, other = secondary).
        var languageIcon = new IconTile("") { Bounds = new Rectangle(24, 222, AppTheme.SettingsDialogIconSize, AppTheme.SettingsDialogIconSize) };
        ConfigureSectionLabel(_languageTitleLabel, new Rectangle(80, 212, 268, 20));

        ConfigureLanguageButton(_languageRuButton, Strings.LanguageRussian, new Rectangle(80, 234, 130, AppTheme.SettingsDialogFieldHeight), AppLanguage.Russian);
        ConfigureLanguageButton(_languageEnButton, Strings.LanguageEnglish, new Rectangle(218, 234, 130, AppTheme.SettingsDialogFieldHeight), AppLanguage.English);
        _languageRuButton.TabIndex = 3;
        _languageEnButton.TabIndex = 4;

        // Inline message area (validation / token-check result) replaces all MessageBoxes.
        _inlineMessage.AutoSize = false;
        _inlineMessage.Font = AppTheme.DialogHelpFont;
        _inlineMessage.BackColor = Color.Transparent;
        _inlineMessage.ForeColor = AppTheme.TextSecondary;
        _inlineMessage.TextAlign = ContentAlignment.MiddleLeft;
        _inlineMessage.Bounds = new Rectangle(24, 280, 324, 16);
        _inlineMessage.Text = string.Empty;

        var footerTop = 308;
        _saveButton.Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
        _saveButton.SetBounds(228, footerTop, 120, AppTheme.SettingsDialogButtonHeight);
        _saveButton.TabIndex = 7;
        _saveButton.Click += SaveButton_Click;

        _cancelButton.Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Regular, GraphicsUnit.Point);
        _cancelButton.SetBounds(144, footerTop, 76, AppTheme.SettingsDialogButtonHeight);
        _cancelButton.TabIndex = 6;
        _cancelButton.Click += (_, _) => DialogResult = DialogResult.Cancel;

        Controls.Add(appMark);
        Controls.Add(_titleLabel);
        Controls.Add(_closeButton);
        Controls.Add(tokenIcon);
        Controls.Add(_tokenTitleLabel);
        Controls.Add(tokenField);
        Controls.Add(_tokenHelpLink);
        Controls.Add(_tokenCheckButton);
        Controls.Add(sectionDivider);
        Controls.Add(hotkeyIcon);
        Controls.Add(_hotkeyTitleLabel);
        Controls.Add(hotkeyField);
        Controls.Add(languageDivider);
        Controls.Add(languageIcon);
        Controls.Add(_languageTitleLabel);
        Controls.Add(_languageRuButton);
        Controls.Add(_languageEnButton);
        Controls.Add(_inlineMessage);
        Controls.Add(_cancelButton);
        Controls.Add(_saveButton);

        _tokenBox.TabIndex = 0;
        _hotkeyBox.TabIndex = 1;
        AcceptButton = _saveButton;
        CancelButton = _cancelButton;

        ApplyDialogLanguage();
    }

    public AppLanguage SelectedLanguage => _selectedLanguage;

    private void ConfigureLanguageButton(FluentButton button, string text, Rectangle bounds, AppLanguage language)
    {
        button.Text = text;
        button.Font = AppTheme.SecondaryButtonFont;
        button.Bounds = bounds;
        button.Click += (_, _) => SelectLanguage(language);
    }

    private void SelectLanguage(AppLanguage language)
    {
        if (_selectedLanguage == language)
        {
            return;
        }

        _selectedLanguage = language;
        Strings.Language = language;
        ClearInlineMessage();
        ApplyDialogLanguage();
    }

    // Applies every localized string in the dialog and reflects the selected language in the
    // segmented switch (selected = primary/accent, other = secondary). Re-run on every toggle.
    private void ApplyDialogLanguage()
    {
        Text = Strings.Settings;
        _titleLabel.Text = Strings.Settings;
        _closeButton.AccessibleName = Strings.CloseSettings;

        _tokenTitleLabel.Text = Strings.TokenSection;
        _tokenCheckButton.Text = Strings.CheckTokenButton;
        _tokenCheckButton.AccessibleName = Strings.CheckTokenAccessible;
        _tokenPeekButton.AccessibleName = Strings.ShowOrHideToken;

        _hotkeyTitleLabel.Text = Strings.HotkeySection;
        _hotkeyClearButton.AccessibleName = Strings.ClearHotkey;
        _hotkeyChangeButton.Text = Strings.ChangeHotkeyButton;
        _hotkeyChangeButton.AccessibleName = Strings.ChangeHotkeyAccessible;

        _languageTitleLabel.Text = Strings.LanguageSection;

        _saveButton.Text = Strings.SaveButton;
        _saveButton.AccessibleName = Strings.SaveSettings;
        _cancelButton.Text = Strings.Cancel;
        _cancelButton.AccessibleName = Strings.Cancel;

        _languageRuButton.Variant = _selectedLanguage == AppLanguage.Russian
            ? FluentButtonVariant.Primary
            : FluentButtonVariant.Secondary;
        _languageEnButton.Variant = _selectedLanguage == AppLanguage.English
            ? FluentButtonVariant.Primary
            : FluentButtonVariant.Secondary;
        _languageRuButton.Invalidate();
        _languageEnButton.Invalidate();
    }

    private static void ConfigureTextBox(TextBox textBox, string text)
    {
        textBox.BorderStyle = BorderStyle.None;
        textBox.BackColor = AppTheme.Surface;
        textBox.ForeColor = AppTheme.TextPrimary;
        textBox.Font = AppTheme.DialogFieldFont;
        textBox.Text = text;
        textBox.TabStop = true;
    }

    // Configures a reused section-header label (text is set later by ApplyDialogLanguage).
    private static void ConfigureSectionLabel(Label label, Rectangle bounds)
    {
        label.AutoSize = false;
        label.Font = AppTheme.DialogSectionFont;
        label.ForeColor = AppTheme.TextPrimary;
        label.BackColor = Color.Transparent;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.Bounds = bounds;
    }

    private void HotkeyBox_KeyDown(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        if (TryCreateHotkey(e, out var gesture))
        {
            _hotkey = gesture;
            _hotkeyBox.Text = gesture.ToString();
            _hotkeyBox.SelectAll();
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        // Inline validation — no MessageBox.
        if (!HotkeyGesture.TryParse(_hotkeyBox.Text, out var parsed))
        {
            ShowInlineMessage(Strings.HotkeyPrompt, isError: true);
            _hotkeyBox.Focus();
            return;
        }

        _hotkey = parsed;
        TodoistToken = string.IsNullOrWhiteSpace(_tokenBox.Text) ? null : _tokenBox.Text.Trim();
        DialogResult = DialogResult.OK;
    }

    private void OpenDeveloperPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = DeveloperUrl, UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or System.IO.FileNotFoundException)
        {
            ShowInlineMessage(Strings.OpenPageFailed, isError: true);
        }
    }

    private async void TokenCheckButton_Click(object? sender, EventArgs e)
    {
        var token = _tokenBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            ShowInlineMessage(Strings.EnterTokenToCheck, isError: true);
            return;
        }

        if (_todoistClient is null)
        {
            ShowInlineMessage(Strings.CheckUnavailable, isError: true);
            return;
        }

        _tokenCheckButton.Enabled = false;
        ShowInlineMessage(Strings.CheckingToken, isError: false);
        try
        {
            var ok = await _todoistClient.ValidateTokenAsync(token);
            ShowInlineMessage(ok ? Strings.TokenValid : Strings.TokenInvalid, isError: !ok);
        }
        catch (Exception ex) when (ex is TodoistApiException or HttpRequestException or TaskCanceledException)
        {
            ShowInlineMessage(Strings.TodoistUnavailableRetry, isError: true);
        }
        finally
        {
            _tokenCheckButton.Enabled = true;
        }
    }

    private void ShowInlineMessage(string text, bool isError)
    {
        _inlineMessage.ForeColor = isError ? AppTheme.OverdueText : AppTheme.Success;
        _inlineMessage.Text = text;
    }

    private void ClearInlineMessage()
    {
        _inlineMessage.Text = string.Empty;
    }

    private static bool TryCreateHotkey(KeyEventArgs e, out HotkeyGesture gesture)
    {
        gesture = HotkeyGesture.Default;
        var key = e.KeyCode;
        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        if (e.Control)
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (e.Alt)
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (e.Shift)
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (modifiers == HotkeyModifiers.None)
        {
            return false;
        }

        var keyName = NormalizeKeyName(key);
        gesture = new HotkeyGesture(modifiers, (int)key, keyName);
        return true;
    }

    private static string NormalizeKeyName(Keys key)
    {
        return key switch
        {
            Keys.Space => "Space",
            Keys.Return => "Enter",
            Keys.Escape => "Esc",
            Keys.Delete => "Delete",
            Keys.Insert => "Insert",
            Keys.PageUp => "PageUp",
            Keys.PageDown => "PageDown",
            >= Keys.A and <= Keys.Z => key.ToString(),
            >= Keys.D0 and <= Keys.D9 => ((char)('0' + key - Keys.D0)).ToString(),
            _ => key.ToString()
        };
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

    private void ApplyWindowRegion()
    {
        Region?.Dispose();
        if (ClientSize.Width <= 1 || ClientSize.Height <= 1)
        {
            Region = null;
            return;
        }

        using var path = AppTheme.RoundedRectangle(ClientRectangle, AppTheme.RadiusWindow);
        Region = new Region(path);
        Invalidate();
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private sealed class IconTile : Control
    {
        private readonly string _glyph;

        public IconTile(string glyph)
        {
            _glyph = glyph;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent?.BackColor ?? AppTheme.Canvas);

            var bounds = ClientRectangle;
            bounds.Inflate(-1, -1);
            using var path = AppTheme.RoundedRectangle(bounds, 8);
            using var fill = new LinearGradientBrush(bounds, AppTheme.LavenderSurfaceLight, AppTheme.LavenderSurface, LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillPath(fill, path);

            TextRenderer.DrawText(
                e.Graphics,
                _glyph,
                new Font("Segoe MDL2 Assets", 13F, FontStyle.Regular, GraphicsUnit.Point),
                bounds,
                AppTheme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private sealed class RoundedFieldPanel : Panel
    {
        public RoundedFieldPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent?.BackColor ?? AppTheme.Canvas);

            var bounds = ClientRectangle;
            bounds.Inflate(-1, -1);
            using var path = AppTheme.RoundedRectangle(bounds, 8);
            using var fill = new SolidBrush(AppTheme.Surface);
            using var pen = new Pen(AppTheme.Border);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(pen, path);

            base.OnPaint(e);
        }
    }
}
