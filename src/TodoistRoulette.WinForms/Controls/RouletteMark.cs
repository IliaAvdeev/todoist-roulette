using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace TodoistRoulette.WinForms.Controls;

internal sealed class RouletteMark : Control
{
    private Bitmap? _iconBitmap;
    private int _iconSize;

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
        var size = Math.Min(Width, Height);
        if (size <= 0)
        {
            return;
        }

        var parentBackColor = Parent?.BackColor;
        e.Graphics.Clear(parentBackColor is { A: > 0 } ? parentBackColor.Value : AppTheme.Canvas);

        EnsureIconBitmap(size);
        if (_iconBitmap is null)
        {
            return;
        }

        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var x = (Width - size) / 2;
        var y = (Height - size) / 2;
        e.Graphics.DrawImage(_iconBitmap, x, y, size, size);
    }

    private void EnsureIconBitmap(int size)
    {
        if (_iconBitmap is not null && _iconSize == size)
        {
            return;
        }

        _iconBitmap?.Dispose();
        _iconBitmap = null;

        using var baseIcon = ResourceLoader.LoadAppIcon();
        using var sized = new Icon(baseIcon, new Size(size, size));
        _iconBitmap = sized.ToBitmap();
        _iconSize = size;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iconBitmap?.Dispose();
            _iconBitmap = null;
        }
        base.Dispose(disposing);
    }
}
