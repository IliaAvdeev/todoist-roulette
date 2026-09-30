using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace TodoistRoulette.WinForms.Controls;

internal enum FluentButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    DangerGhost,

    /// <summary>Tonal success: success-weak fill + success text (not a heavy solid green).</summary>
    SuccessTonal
}

internal sealed class FluentButton : Button
{
    private bool _hovered;
    private bool _pressed;

    public FluentButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = AppTheme.ButtonFont;
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
        TabStop = true;
        UseMnemonic = false;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public FluentButtonVariant Variant { get; set; } = FluentButtonVariant.Secondary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? IconGlyph { get; set; }

    /// <summary>
    /// Clockwise rotation of the icon glyph in degrees. Non-zero values render the icon
    /// through GDI+ DrawString (transform-capable) instead of TextRenderer; used to spin
    /// the sync button's glyph while a refresh is in flight.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Browsable(false)]
    public float IconRotationDegrees { get; set; }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? AppTheme.Canvas);

        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        var radius = Math.Min(AppTheme.RadiusMedium, bounds.Height / 2);
        using var body = AppTheme.RoundedRectangle(bounds, radius);

        PaintBody(e.Graphics, body, bounds);
        PaintText(e.Graphics, bounds);

        if (Focused && ShowFocusCues)
        {
            using var focus = AppTheme.RoundedRectangle(bounds, radius);
            using var pen = new Pen(AppTheme.Focus, 2F);
            e.Graphics.DrawPath(pen, focus);
        }
    }

    private void PaintBody(Graphics graphics, GraphicsPath body, Rectangle bounds)
    {
        if (!Enabled)
        {
            using var disabledBrush = new SolidBrush(AppTheme.DisabledSurface);
            using var disabledPen = new Pen(AppTheme.Border);
            graphics.FillPath(disabledBrush, body);
            graphics.DrawPath(disabledPen, body);
            return;
        }

        if (Variant == FluentButtonVariant.Primary)
        {
            var start = _pressed ? AppTheme.AccentPressed : _hovered ? AppTheme.AccentHover : AppTheme.Accent;
            var end = _pressed ? AppTheme.AccentPressedEnd : _hovered ? AppTheme.AccentHoverEnd : AppTheme.AccentEnd;
            using var brush = new LinearGradientBrush(bounds, start, end, LinearGradientMode.Horizontal);
            graphics.FillPath(brush, body);
            return;
        }

        if (Variant == FluentButtonVariant.SuccessTonal)
        {
            // Tonal: success-weak surface, slightly stronger on hover/press, with a soft success border.
            var surface = _pressed || _hovered
                ? Blend(AppTheme.SuccessSurface, AppTheme.Success, _pressed ? 0.22F : 0.12F)
                : AppTheme.SuccessSurface;
            using var brush = new SolidBrush(surface);
            using var pen = new Pen(Color.FromArgb(90, AppTheme.Success));
            graphics.FillPath(brush, body);
            graphics.DrawPath(pen, body);
            return;
        }

        if (Variant is FluentButtonVariant.Ghost or FluentButtonVariant.DangerGhost)
        {
            if (_hovered || _pressed)
            {
                var surface = Variant == FluentButtonVariant.DangerGhost && _hovered
                    ? AppTheme.WindowButtonDangerHover
                    : _pressed ? AppTheme.SurfacePressed : AppTheme.SurfaceHover;
                using var brush = new SolidBrush(surface);
                graphics.FillPath(brush, body);
            }

            return;
        }

        using var surfaceBrush = new SolidBrush(_pressed ? AppTheme.SurfacePressed : _hovered ? AppTheme.SurfaceHover : AppTheme.Surface);
        using var borderPen = new Pen(_hovered ? AppTheme.BorderStrong : AppTheme.Border);
        graphics.FillPath(surfaceBrush, body);
        graphics.DrawPath(borderPen, body);
    }

    private void PaintText(Graphics graphics, Rectangle bounds)
    {
        Color textColor;
        if (!Enabled)
        {
            textColor = AppTheme.TextMuted;
        }
        else if (Variant == FluentButtonVariant.Primary ||
                 (Variant == FluentButtonVariant.DangerGhost && _hovered))
        {
            textColor = Color.White;
        }
        else if (Variant == FluentButtonVariant.SuccessTonal)
        {
            textColor = AppTheme.Success;
        }
        else
        {
            textColor = AppTheme.TextPrimary;
        }

        if (!string.IsNullOrWhiteSpace(IconGlyph))
        {
            PaintIconAndText(graphics, bounds, textColor);
            return;
        }

        TextRenderer.DrawText(
            graphics,
            Text,
            Font,
            bounds,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void PaintIconAndText(Graphics graphics, Rectangle bounds, Color textColor)
    {
        // Reserve horizontal breathing room so the icon never sits flush against the rounded
        // edge when the label is nearly as wide as the button (e.g. the long
        // "Pick another task" secondary action). Icon-only chrome buttons keep their exact
        // centering, so only inset when there is a text label.
        if (!string.IsNullOrWhiteSpace(Text))
        {
            bounds.Inflate(-AppTheme.ButtonContentPadding, 0);
            if (bounds.Width <= 0)
            {
                return;
            }
        }

        var iconSize = new Size(AppTheme.ReferenceIconSize, AppTheme.ReferenceIconSize);
        var iconGap = AppTheme.Space1;
        using var fittedFont = FitTextFont(graphics, bounds.Width - iconSize.Width - iconGap);
        var textFont = fittedFont ?? Font;
        var textSize = string.IsNullOrWhiteSpace(Text)
            ? Size.Empty
            : TextRenderer.MeasureText(graphics, Text, textFont, bounds.Size, TextFormatFlags.NoPadding);
        if (textSize.Width > 0 && iconSize.Width + iconGap + textSize.Width > bounds.Width)
        {
            iconGap = 0;
        }

        var totalWidth = iconSize.Width + (textSize.Width == 0 ? 0 : iconGap + textSize.Width);
        var iconX = bounds.Left + Math.Max(0, (bounds.Width - totalWidth) / 2);
        var iconBounds = new Rectangle(iconX, bounds.Top + (bounds.Height - iconSize.Height) / 2, iconSize.Width, iconSize.Height);

        if (string.IsNullOrWhiteSpace(Text) && PaintChromeGlyph(graphics, iconBounds, textColor))
        {
            return;
        }

        DrawIconGlyph(graphics, iconBounds, textColor);

        if (textSize.Width == 0)
        {
            return;
        }

        var textBounds = new Rectangle(iconBounds.Right + iconGap, bounds.Top, bounds.Right - iconBounds.Right - iconGap, bounds.Height);
        TextRenderer.DrawText(
            graphics,
            Text,
            textFont,
            textBounds,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private void DrawIconGlyph(Graphics graphics, Rectangle bounds, Color textColor)
    {
        // TextRenderer ignores world transforms, so the crisp GDI path is kept for the
        // resting state and rotation switches to a transformed DrawString.
        if (IconRotationDegrees is < 0.01F and > -0.01F)
        {
            TextRenderer.DrawText(
                graphics,
                IconGlyph,
                AppTheme.IconFont,
                bounds,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            return;
        }

        var state = graphics.Save();
        try
        {
            graphics.TranslateTransform(bounds.Left + bounds.Width / 2F, bounds.Top + bounds.Height / 2F);
            graphics.RotateTransform(IconRotationDegrees);
            using var brush = new SolidBrush(textColor);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            graphics.DrawString(IconGlyph, AppTheme.IconFont, brush, 0F, 0F, format);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private bool PaintChromeGlyph(Graphics graphics, Rectangle bounds, Color textColor)
    {
        if (IconGlyph is not ("\uE921" or "\uE8BB"))
        {
            return false;
        }

        using var pen = new Pen(textColor, 1.45F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        var centerX = bounds.Left + bounds.Width / 2F;
        var centerY = bounds.Top + bounds.Height / 2F;

        if (IconGlyph == "\uE921")
        {
            graphics.DrawLine(pen, centerX - 4.5F, centerY, centerX + 4.5F, centerY);
            return true;
        }

        graphics.DrawLine(pen, centerX - 4.5F, centerY - 4.5F, centerX + 4.5F, centerY + 4.5F);
        graphics.DrawLine(pen, centerX + 4.5F, centerY - 4.5F, centerX - 4.5F, centerY + 4.5F);
        return true;
    }

    private static Color Blend(Color from, Color to, float amount)
    {
        amount = Math.Clamp(amount, 0F, 1F);
        return Color.FromArgb(
            from.A,
            (int)(from.R + (to.R - from.R) * amount),
            (int)(from.G + (to.G - from.G) * amount),
            (int)(from.B + (to.B - from.B) * amount));
    }

    private Font? FitTextFont(Graphics graphics, int maxTextWidth)
    {
        if (string.IsNullOrWhiteSpace(Text) || maxTextWidth <= 0)
        {
            return null;
        }

        var size = Font.SizeInPoints;
        Font? fitted = null;
        while (size > 7F)
        {
            var candidate = fitted ?? Font;
            var measured = TextRenderer.MeasureText(graphics, Text, candidate, Size.Empty, TextFormatFlags.NoPadding);
            if (measured.Width <= maxTextWidth)
            {
                return fitted;
            }

            size -= 0.5F;
            fitted?.Dispose();
            fitted = new Font(Font.FontFamily, size, Font.Style, GraphicsUnit.Point);
        }

        return fitted;
    }
}
