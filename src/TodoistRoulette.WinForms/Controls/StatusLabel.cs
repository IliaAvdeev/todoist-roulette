using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace TodoistRoulette.WinForms.Controls;

internal sealed class StatusLabel : Control
{
    private bool _isOpen;

    public StatusLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Font = AppTheme.SecondaryTextFont;
        ForeColor = AppTheme.TextSecondary;
        // Placeholder only; MainForm sets the localized online/offline text before this is shown.
        Text = string.Empty;
        MinimumSize = new Size(0, 24);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value)
            {
                return;
            }

            _isOpen = value;
            Invalidate();
        }
    }

    /// <summary>Tight width needed to render the dot (when open) + the current text.</summary>
    public Size GetStatusPreferredSize()
    {
        var textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
        var dotWidth = _isOpen ? AppTheme.ReferenceStatusDotSize + AppTheme.Space1 : 0;
        return new Size(textSize.Width + dotWidth + 2, Math.Max(20, textSize.Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? AppTheme.Canvas);

        var textColor = IsOpen ? AppTheme.Success : AppTheme.TextSecondary;
        var textLeft = Padding.Left;
        if (IsOpen)
        {
            var dotBounds = new Rectangle(
                Padding.Left,
                Padding.Top + (Height - Padding.Vertical - AppTheme.ReferenceStatusDotSize) / 2,
                AppTheme.ReferenceStatusDotSize,
                AppTheme.ReferenceStatusDotSize);
            using var dotBrush = new SolidBrush(AppTheme.Success);
            e.Graphics.FillEllipse(dotBrush, dotBounds);
            textLeft = dotBounds.Right + AppTheme.Space1;
        }

        var textBounds = new Rectangle(
            textLeft,
            Padding.Top,
            Math.Max(0, Width - textLeft - Padding.Right),
            Math.Max(0, Height - Padding.Vertical));

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            textBounds,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }
}
