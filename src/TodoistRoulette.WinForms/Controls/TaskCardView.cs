using System.Drawing.Drawing2D;
using TodoistRoulette.Core;

namespace TodoistRoulette.WinForms.Controls;

/// <summary>
/// Owner-drawn Direction E task card: a rounded surface with a left urgency stripe, a meta row
/// (priority pill + project name with a folder glyph), a possibly-multiline title, and a
/// humanized Russian due line. Fully theme-aware — repaints from <see cref="AppTheme"/> on every
/// paint, so a runtime Light/Dark switch is reflected by a simple Invalidate.
/// </summary>
internal sealed class TaskCardView : Control
{
    private const string FolderGlyph = "\uE8B7";
    private const int StripeInset = 12;
    private const int InnerPad = AppTheme.Space2;
    private const int MetaRowHeight = 22;
    private const int DueRowHeight = 20;

    private bool _hasTask;
    private TodoistPriority _priority = TodoistPriority.P4;
    private string? _projectName;
    private string _title = string.Empty;
    private string _dueText = string.Empty;
    private bool _isOverdue;
    private string? _emptyText;

    public TaskCardView()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
        TabStop = false;
    }

    public void SetEmpty(string message)
    {
        _hasTask = false;
        _emptyText = message;
        Invalidate();
    }

    public void SetTask(TodoistTaskItem task, string dueText, bool isOverdue)
    {
        _hasTask = true;
        _emptyText = null;
        _priority = task.Priority;
        _projectName = string.IsNullOrWhiteSpace(task.ProjectName) ? null : task.ProjectName;
        _title = task.SafeTitle;
        _dueText = dueText;
        _isOverdue = isOverdue;
        Invalidate();
    }

    /// <summary>The X of the card's text column (used by the host to align nothing else, kept simple).</summary>
    public int ContentLeft => StripeInset + AppTheme.StripeWidth + AppTheme.Space2;

    private const int MaxTitleLines = 4;

    /// <summary>Preferred title height for the current width so the host can grow the window.</summary>
    public int GetPreferredTitleHeight(int width)
    {
        if (!_hasTask || string.IsNullOrWhiteSpace(_title))
        {
            return 0;
        }

        // Subtract 2 to match the actual paint area width (bounds.Inflate(-1, -3) shrinks width by 2).
        var textWidth = Math.Max(0, width - ContentLeft - InnerPad - 2);
        var singleLine = TextRenderer.MeasureText("Ag", AppTheme.TaskTitleFont, Size.Empty, TextFormatFlags.NoPadding).Height;
        var full = TextRenderer.MeasureText(
            _title,
            AppTheme.TaskTitleFont,
            new Size(textWidth, int.MaxValue),
            TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        return Math.Min(full, singleLine * MaxTitleLines);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? AppTheme.Canvas);

        var bounds = ClientRectangle;
        bounds.Inflate(-1, -3);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        // Drop shadow + surface (mirrors FluentPanel).
        // Suppressed in dark mode: the high-opacity solid shadow creates a visible second border
        // arc below the card on dark canvas; in light mode the alpha is low enough to look fine.
        if (AppTheme.IsLight)
        {
            var shadowBounds = bounds;
            shadowBounds.Offset(0, 4);
            using var shadowPath = AppTheme.RoundedRectangle(shadowBounds, AppTheme.RadiusLarge);
            using var shadowBrush = new SolidBrush(AppTheme.CardShadow);
            g.FillPath(shadowBrush, shadowPath);
        }

        using (var bodyPath = AppTheme.RoundedRectangle(bounds, AppTheme.RadiusLarge))
        using (var bodyBrush = new SolidBrush(AppTheme.Surface))
        using (var borderPen = new Pen(AppTheme.Border))
        {
            g.FillPath(bodyBrush, bodyPath);
            g.DrawPath(borderPen, bodyPath);
        }

        // Left urgency stripe (AC1).
        var stripeKind = AppThemeRules.StripeFor(_hasTask, _isOverdue);
        if (stripeKind != StripeKind.None)
        {
            var stripeRect = new Rectangle(bounds.Left + StripeInset, bounds.Top + StripeInset, AppTheme.StripeWidth, bounds.Height - StripeInset * 2);
            using var stripeBrush = new SolidBrush(AppTheme.StripeColor(stripeKind));
            using var stripePath = AppTheme.RoundedRectangle(stripeRect, AppTheme.StripeWidth / 2);
            g.FillPath(stripeBrush, stripePath);
        }

        var contentLeft = bounds.Left + ContentLeft;
        var contentRight = bounds.Right - InnerPad;
        var contentWidth = Math.Max(0, contentRight - contentLeft);

        if (!_hasTask)
        {
            var emptyBounds = new Rectangle(contentLeft, bounds.Top, contentWidth, bounds.Height);
            TextRenderer.DrawText(
                g,
                _emptyText ?? string.Empty,
                AppTheme.TaskTitleFont,
                emptyBounds,
                AppTheme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        var y = bounds.Top + InnerPad;

        // Meta row: priority pill + project (AC2).
        var metaRect = new Rectangle(contentLeft, y, contentWidth, MetaRowHeight);
        PaintMetaRow(g, metaRect);
        y += MetaRowHeight + AppTheme.Space1;

        // Due line is anchored to the bottom; the title fills the space between meta and due.
        var dueTop = bounds.Bottom - InnerPad - DueRowHeight;
        var titleHeight = Math.Max(DueRowHeight, dueTop - y - AppTheme.Space1);
        var titleRect = new Rectangle(contentLeft, y, contentWidth, titleHeight);
        PaintRichTitle(g, titleRect);

        // Due line (AC3). Overdue uses red; otherwise secondary text.
        var dueRect = new Rectangle(contentLeft, dueTop, contentWidth, DueRowHeight);
        var dueColor = _isOverdue ? AppTheme.OverdueText : AppTheme.TextSecondary;
        TextRenderer.DrawText(
            g,
            _dueText,
            AppTheme.MetaFont,
            dueRect,
            dueColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void PaintMetaRow(Graphics g, Rectangle bounds)
    {
        var (pillSurface, pillText) = AppTheme.PillFor(_priority);
        var label = _priority.ToString(); // "P1".."P4"
        var labelSize = TextRenderer.MeasureText(g, label, AppTheme.PillFont, Size.Empty, TextFormatFlags.NoPadding);
        var pillWidth = labelSize.Width + AppTheme.Space2;
        var pillRect = new Rectangle(bounds.Left, bounds.Top, pillWidth, bounds.Height);

        using (var pillPath = AppTheme.RoundedRectangle(pillRect, bounds.Height / 2))
        using (var pillBrush = new SolidBrush(pillSurface))
        {
            g.FillPath(pillBrush, pillPath);
        }

        TextRenderer.DrawText(
            g,
            label,
            AppTheme.PillFont,
            pillRect,
            pillText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (_projectName is null)
        {
            return;
        }

        var projectLeft = pillRect.Right + AppTheme.Space1;
        var projectWidth = Math.Max(0, bounds.Right - projectLeft);
        if (projectWidth <= 0)
        {
            return;
        }

        // Folder glyph (Segoe MDL2 Assets E8B7).
        var glyphBounds = new Rectangle(projectLeft, bounds.Top, 16, bounds.Height);
        TextRenderer.DrawText(
            g,
            FolderGlyph,
            AppTheme.MetaIconFont,
            glyphBounds,
            AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var nameRect = new Rectangle(glyphBounds.Right + 2, bounds.Top, Math.Max(0, bounds.Right - glyphBounds.Right - 2), bounds.Height);
        TextRenderer.DrawText(
            g,
            _projectName,
            AppTheme.MetaFont,
            nameRect,
            AppTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    // Renders the title with inline markdown (AC9): **bold** spans and [text](url) links. Performs
    // a simple word-wrapping flow across segments. Plain content renders identically to a normal
    // multi-line label. Clips at area.Bottom and draws "…" at the end of the last visible line.
    private void PaintRichTitle(Graphics g, Rectangle area)
    {
        var segments = MarkdownInline.Parse(_title);
        if (segments.Count == 0)
        {
            return;
        }

        var baseFont = AppTheme.TaskTitleFont; // shared static — do not dispose
        using var boldFont = new Font(baseFont.FontFamily, baseFont.SizeInPoints, FontStyle.Bold, GraphicsUnit.Point);
        var lineHeight = TextRenderer.MeasureText(g, "Ag", baseFont, Size.Empty, TextFormatFlags.NoPadding).Height;

        int x = area.Left;
        int yLine = area.Top;
        int prevLineEndX = area.Left; // x after the last word on the line before each wrap
        const int spaceWidth = 4;

        foreach (var seg in segments)
        {
            var font = seg.Bold ? boldFont : baseFont;
            var color = seg.IsLink ? AppTheme.Accent : AppTheme.TextPrimary;

            // Split into words to support wrapping; preserve spaces between words.
            var words = seg.Text.Split(' ');
            for (var w = 0; w < words.Length; w++)
            {
                var word = words[w];
                if (word.Length == 0)
                {
                    x += spaceWidth;
                    continue;
                }

                var wordWidth = TextRenderer.MeasureText(g, word, font, Size.Empty, TextFormatFlags.NoPadding).Width;
                if (x + wordWidth > area.Right && x > area.Left)
                {
                    prevLineEndX = x;
                    x = area.Left;
                    yLine += lineHeight;
                    if (yLine + lineHeight > area.Bottom)
                    {
                        // Clipped — draw "…" at the end of the last visible line.
                        TextRenderer.DrawText(g, "…", baseFont, new Point(prevLineEndX, yLine - lineHeight),
                            AppTheme.TextMuted, TextFormatFlags.NoPadding);
                        return;
                    }
                }

                TextRenderer.DrawText(g, word, font, new Point(x, yLine), color, TextFormatFlags.NoPadding);
                x += wordWidth;

                if (w < words.Length - 1)
                {
                    x += spaceWidth;
                }
            }
        }
    }
}
