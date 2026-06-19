using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace TodoistRoulette.WinForms.Controls;

internal sealed class RouletteMark : Control
{
    public RouletteMark()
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

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowTile { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var parentBackColor = Parent?.BackColor;
        e.Graphics.Clear(parentBackColor is { A: > 0 } ? parentBackColor.Value : AppTheme.Canvas);

        var size = Math.Min(Width, Height);
        if (size <= 0)
        {
            return;
        }

        // Ring + checkmark matching the App.ico badge: ~14% margin, single accent stroke.
        var strokeWidth = Math.Max(1.5F, size * 0.12F);
        var margin = (int)Math.Round(size * 0.14F);
        var strokeInset = (int)Math.Ceiling(strokeWidth / 2F) + 1;
        var inset = margin + strokeInset;
        var ringSize = size - inset * 2;
        if (ringSize <= 0)
        {
            return;
        }

        var ringX = (Width - ringSize) / 2;
        var ringY = (Height - ringSize) / 2;
        var ringBounds = new Rectangle(ringX, ringY, ringSize, ringSize);

        using (var ringPen = new Pen(AppTheme.Accent, strokeWidth))
        {
            e.Graphics.DrawEllipse(ringPen, ringBounds);
        }

        // Checkmark occupies the inner 60% of the ring area.
        var checkInset = (int)(ringSize * 0.20F);
        var checkArea = ringBounds;
        checkArea.Inflate(-checkInset, -checkInset);

        using var checkPen = new Pen(AppTheme.Accent, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        var p1 = new PointF(checkArea.Left + checkArea.Width * 0.20F, checkArea.Top + checkArea.Height * 0.52F);
        var p2 = new PointF(checkArea.Left + checkArea.Width * 0.42F, checkArea.Top + checkArea.Height * 0.74F);
        var p3 = new PointF(checkArea.Left + checkArea.Width * 0.80F, checkArea.Top + checkArea.Height * 0.28F);
        e.Graphics.DrawLines(checkPen, [p1, p2, p3]);
    }
}
