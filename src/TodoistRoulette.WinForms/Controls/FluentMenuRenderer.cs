using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TodoistRoulette.WinForms.Controls;

/// <summary>
/// Color table that maps the WinForms menu chrome onto the app's Fluent light palette
/// (white surface, lavender selection, soft border) instead of the default system gray.
/// </summary>
internal sealed class FluentMenuColorTable : ProfessionalColorTable
{
    public FluentMenuColorTable()
    {
        UseSystemColors = false;
    }

    public override Color ToolStripDropDownBackground => AppTheme.Surface;
    public override Color ImageMarginGradientBegin => AppTheme.Surface;
    public override Color ImageMarginGradientMiddle => AppTheme.Surface;
    public override Color ImageMarginGradientEnd => AppTheme.Surface;
    public override Color MenuBorder => AppTheme.Border;
    public override Color MenuItemBorder => AppTheme.LavenderSurface;
    public override Color MenuItemSelected => AppTheme.LavenderSurface;
    public override Color MenuItemSelectedGradientBegin => AppTheme.LavenderSurface;
    public override Color MenuItemSelectedGradientEnd => AppTheme.LavenderSurface;
    public override Color MenuItemPressedGradientBegin => AppTheme.SurfacePressed;
    public override Color MenuItemPressedGradientEnd => AppTheme.SurfacePressed;
    public override Color SeparatorDark => AppTheme.Border;
    public override Color SeparatorLight => AppTheme.Border;
}

/// <summary>
/// Owner-draws the tray <see cref="ContextMenuStrip"/> so it matches the rest of the
/// app: white rounded surface, soft border, lavender rounded selection, and accent text
/// on the hovered item. Mirrors the look of <see cref="FluentButton"/>.
/// </summary>
internal sealed class FluentMenuRenderer : ToolStripProfessionalRenderer
{
    public FluentMenuRenderer()
        : base(new FluentMenuColorTable())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(Point.Empty, e.ToolStrip.Size);
        using var body = AppTheme.RoundedRectangle(new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1), AppTheme.RadiusMedium);
        using var fill = new SolidBrush(AppTheme.Surface);
        e.Graphics.FillPath(fill, body);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(Point.Empty, e.ToolStrip.Size);
        using var border = AppTheme.RoundedRectangle(new Rectangle(0, 0, bounds.Width - 1, bounds.Height - 1), AppTheme.RadiusMedium);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawPath(pen, border);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!(e.Item.Selected || e.Item.Pressed) || !e.Item.Enabled)
        {
            return;
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(2, 1, e.Item.Width - 5, e.Item.Height - 2);
        using var path = AppTheme.RoundedRectangle(bounds, AppTheme.RadiusSmall);
        using var fill = new SolidBrush(e.Item.Pressed ? AppTheme.SurfacePressed : AppTheme.LavenderSurface);
        e.Graphics.FillPath(fill, path);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextFont = AppTheme.BodyFont;
        e.TextColor = !e.Item.Enabled
            ? AppTheme.TextMuted
            : e.Item.Selected || e.Item.Pressed
                ? AppTheme.Accent
                : AppTheme.TextPrimary;
        base.OnRenderItemText(e);
    }
}
