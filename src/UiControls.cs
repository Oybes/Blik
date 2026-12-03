using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Blik;

internal static class Theme
{
    public static readonly Color Canvas = Color.FromArgb(11, 17, 28);
    public static readonly Color Surface = Color.FromArgb(20, 30, 47);
    public static readonly Color SurfaceElevated = Color.FromArgb(26, 39, 60);
    public static readonly Color SurfaceHover = Color.FromArgb(34, 50, 75);
    public static readonly Color SurfacePressed = Color.FromArgb(21, 32, 49);
    public static readonly Color SurfaceDisabled = Color.FromArgb(16, 24, 38);
    public static readonly Color InputBg = Color.FromArgb(13, 21, 34);
    public static readonly Color KeycapBg = Color.FromArgb(14, 22, 36);
    public static readonly Color KeycapPrimaryBg = Color.FromArgb(16, 38, 43);

    public static readonly Color Border = Color.FromArgb(40, 56, 80);
    public static readonly Color BorderSubtle = Color.FromArgb(30, 43, 64);
    public static readonly Color BorderStrong = Color.FromArgb(62, 86, 118);

    public static readonly Color Ink = Color.FromArgb(237, 244, 255);
    public static readonly Color InkSecondary = Color.FromArgb(166, 184, 208);
    public static readonly Color InkSubtle = Color.FromArgb(124, 146, 175);
    public static readonly Color InkDisabled = Color.FromArgb(92, 110, 136);

    public static readonly Color Mint = Color.FromArgb(94, 235, 182);
    public static readonly Color MintHover = Color.FromArgb(126, 244, 199);
    public static readonly Color MintPressed = Color.FromArgb(72, 212, 160);
    public static readonly Color MintInk = Color.FromArgb(8, 21, 27);
    public static readonly Color MintSoft = Color.FromArgb(30, 94, 235, 182);
    public static readonly Color MintSelection = Color.FromArgb(31, 56, 74);
    public static readonly Color MintBorder = Color.FromArgb(96, 94, 235, 182);

    public static readonly Color Coral = Color.FromArgb(255, 112, 128);
    public static readonly Color CoralBright = Color.FromArgb(255, 148, 158);
    public static readonly Color CoralSurface = Color.FromArgb(54, 24, 35);
    public static readonly Color CoralSurfaceHover = Color.FromArgb(68, 30, 44);
    public static readonly Color CoralSurfacePressed = Color.FromArgb(45, 20, 30);
    public static readonly Color CoralBorder = Color.FromArgb(196, 82, 99);

    public static readonly Color Amber = Color.FromArgb(246, 193, 108);
    public static readonly Color FocusRing = Color.FromArgb(126, 244, 199);

    public static void ApplyWindowChrome(IntPtr handle)
    {
        try
        {
            int dark = 1;
            if (DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0)
                _ = DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));

            int caption = ColorTranslator.ToWin32(Theme.Canvas);
            _ = DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));

            int text = ColorTranslator.ToWin32(Theme.Ink);
            _ = DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));

            int border = ColorTranslator.ToWin32(Theme.Border);
            _ = DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
        }
        catch { }
    }

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static Font CreateFont(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style, GraphicsUnit.Point);

    public static Font CreateMonoFont(float size, FontStyle style = FontStyle.Regular) =>
        new("Consolas", size, style, GraphicsUnit.Point);
}

internal enum GlyphKind
{
    Crop,
    Monitor,
    Video,
    RecordDot,
    LongShot,
    Folder,
    OpenExternal,
    Copy,
    Plus,
    Check,
    Close,
    ChevronDown
}

internal enum BlikButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    DangerGhost
}

internal enum StatusTone
{
    Idle,
    Success,
    Active,
    Recording,
    Warning,
    Error
}

internal static class Shapes
{
    public static GraphicsPath RoundedPath(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }
        float r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
        if (r <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }
        float d = r * 2f;
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRoundedRectangle(this Graphics graphics, Brush brush, Rectangle bounds, int radius) =>
        FillRoundedRectangle(graphics, brush, (RectangleF)bounds, radius);

    public static void FillRoundedRectangle(this Graphics graphics, Brush brush, RectangleF bounds, float radius)
    {
        using var path = RoundedPath(bounds, radius);
        graphics.FillPath(brush, path);
    }

    public static void DrawRoundedRectangle(this Graphics graphics, Pen pen, Rectangle bounds, int radius) =>
        DrawRoundedRectangle(graphics, pen, (RectangleF)bounds, radius);

    public static void DrawRoundedRectangle(this Graphics graphics, Pen pen, RectangleF bounds, float radius)
    {
        using var path = RoundedPath(bounds, radius);
        graphics.DrawPath(pen, path);
    }

    public static void DrawGlyph(Graphics g, GlyphKind kind, RectangleF r, Color color, float stroke)
    {
        using var pen = new Pen(color, stroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(color);

        float x = r.X;
        float y = r.Y;
        float w = r.Width;
        float h = r.Height;

        switch (kind)
        {
            case GlyphKind.Crop:
            {
                float c = w * 0.28f;
                // Four viewfinder corner brackets
                g.DrawLines(pen, [new PointF(x, y + c), new PointF(x, y), new PointF(x + c, y)]);
                g.DrawLines(pen, [new PointF(x + w - c, y), new PointF(x + w, y), new PointF(x + w, y + c)]);
                g.DrawLines(pen, [new PointF(x + w, y + h - c), new PointF(x + w, y + h), new PointF(x + w - c, y + h)]);
                g.DrawLines(pen, [new PointF(x + c, y + h), new PointF(x, y + h), new PointF(x, y + h - c)]);
                // Subtle center target dot
                float dot = Math.Max(2.2f, w * 0.16f);
                g.FillEllipse(brush, x + (w - dot) / 2f, y + (h - dot) / 2f, dot, dot);
                break;
            }
            case GlyphKind.Monitor:
            {
                var screen = new RectangleF(x, y + h * 0.06f, w, h * 0.66f);
                g.DrawRoundedRectangle(pen, screen, Math.Max(1.5f, w * 0.14f));
                g.DrawLine(pen, x + w * 0.5f, screen.Bottom, x + w * 0.5f, y + h * 0.92f);
                g.DrawLine(pen, x + w * 0.28f, y + h * 0.92f, x + w * 0.72f, y + h * 0.92f);
                break;
            }
            case GlyphKind.Video:
            {
                var body = new RectangleF(x, y + h * 0.2f, w * 0.66f, h * 0.6f);
                g.DrawRoundedRectangle(pen, body, Math.Max(1.5f, w * 0.14f));
                PointF[] lens =
                [
                    new(body.Right + w * 0.06f, y + h * 0.42f),
                    new(x + w, y + h * 0.26f),
                    new(x + w, y + h * 0.74f),
                    new(body.Right + w * 0.06f, y + h * 0.58f)
                ];
                g.DrawPolygon(pen, lens);
                break;
            }
            case GlyphKind.RecordDot:
            {
                using var halo = new SolidBrush(Color.FromArgb(64, color));
                g.FillEllipse(halo, x, y, w, h);
                float inset = w * 0.22f;
                g.FillEllipse(brush, x + inset, y + inset, w - inset * 2f, h - inset * 2f);
                break;
            }
            case GlyphKind.LongShot:
            {
                var frame = new RectangleF(x + w * 0.14f, y, w * 0.72f, h);
                g.DrawRoundedRectangle(pen, frame, Math.Max(1.5f, w * 0.14f));
                g.DrawLine(pen, frame.Left + w * 0.15f, y + h * 0.30f, frame.Right - w * 0.15f, y + h * 0.30f);
                g.DrawLine(pen, frame.Left + w * 0.15f, y + h * 0.52f, frame.Right - w * 0.15f, y + h * 0.52f);
                // Small downward chevron indicating scroll
                g.DrawLines(pen,
                [
                    new PointF(x + w * 0.36f, y + h * 0.68f),
                    new PointF(x + w * 0.50f, y + h * 0.82f),
                    new PointF(x + w * 0.64f, y + h * 0.68f)
                ]);
                break;
            }
            case GlyphKind.Folder:
            {
                PointF[] pts =
                [
                    new(x, y + h * 0.22f),
                    new(x + w * 0.36f, y + h * 0.22f),
                    new(x + w * 0.48f, y + h * 0.36f),
                    new(x + w, y + h * 0.36f),
                    new(x + w, y + h * 0.88f),
                    new(x, y + h * 0.88f)
                ];
                g.DrawPolygon(pen, pts);
                break;
            }
            case GlyphKind.OpenExternal:
            {
                float m = w * 0.46f;
                g.DrawLines(pen,
                [
                    new PointF(x + m, y + h * 0.16f),
                    new PointF(x + w * 0.12f, y + h * 0.16f),
                    new PointF(x + w * 0.12f, y + h * 0.88f),
                    new PointF(x + w * 0.84f, y + h * 0.88f),
                    new PointF(x + w * 0.84f, y + h * 0.54f)
                ]);
                g.DrawLine(pen, x + w * 0.46f, y + h * 0.54f, x + w * 0.88f, y + h * 0.12f);
                g.DrawLines(pen,
                [
                    new PointF(x + w * 0.60f, y + h * 0.12f),
                    new PointF(x + w * 0.88f, y + h * 0.12f),
                    new PointF(x + w * 0.88f, y + h * 0.40f)
                ]);
                break;
            }
            case GlyphKind.Copy:
            {
                var front = new RectangleF(x + w * 0.28f, y + h * 0.28f, w * 0.64f, h * 0.64f);
                g.DrawRoundedRectangle(pen, front, Math.Max(1.2f, w * 0.12f));
                g.DrawLines(pen,
                [
                    new PointF(x + w * 0.26f, y + h * 0.68f),
                    new PointF(x + w * 0.08f, y + h * 0.68f),
                    new PointF(x + w * 0.08f, y + h * 0.08f),
                    new PointF(x + w * 0.68f, y + h * 0.08f),
                    new PointF(x + w * 0.68f, y + h * 0.26f)
                ]);
                break;
            }
            case GlyphKind.Plus:
            {
                float cx = x + w / 2f;
                float cy = y + h / 2f;
                g.DrawLine(pen, cx, y + h * 0.16f, cx, y + h * 0.84f);
                g.DrawLine(pen, x + w * 0.16f, cy, x + w * 0.84f, cy);
                break;
            }
            case GlyphKind.Check:
            {
                g.DrawLines(pen,
                [
                    new PointF(x + w * 0.14f, y + h * 0.52f),
                    new PointF(x + w * 0.40f, y + h * 0.78f),
                    new PointF(x + w * 0.88f, y + h * 0.24f)
                ]);
                break;
            }
            case GlyphKind.Close:
            {
                g.DrawLine(pen, x + w * 0.20f, y + h * 0.20f, x + w * 0.80f, y + h * 0.80f);
                g.DrawLine(pen, x + w * 0.80f, y + h * 0.20f, x + w * 0.20f, y + h * 0.80f);
                break;
            }
            case GlyphKind.ChevronDown:
            {
                g.DrawLines(pen,
                [
                    new PointF(x + w * 0.16f, y + h * 0.34f),
                    new PointF(x + w * 0.50f, y + h * 0.68f),
                    new PointF(x + w * 0.84f, y + h * 0.34f)
                ]);
                break;
            }
        }
    }
}

internal sealed class ActionCardButton : Button
{
    private readonly Font titleFont;
    private readonly Font subtitleFont;
    private readonly Font badgeFont;
    private readonly Font timerFont;
    private bool hovered;
    private bool pressed;

    public string Title { get; private set; }
    public string Subtitle { get; private set; }
    public string ShortcutText { get; private set; }
    public GlyphKind Glyph { get; set; }
    public bool IsPrimary { get; }
    public bool IsRecording { get; private set; }
    public string? TimerText { get; private set; }

    public ActionCardButton(string title, string subtitle, string shortcut, GlyphKind glyph, bool isPrimary = false)
    {
        Title = title;
        Subtitle = subtitle;
        ShortcutText = shortcut;
        Glyph = glyph;
        IsPrimary = isPrimary;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        TabStop = true;

        titleFont = Theme.CreateFont(10.5f, isPrimary ? FontStyle.Bold : FontStyle.Bold);
        subtitleFont = Theme.CreateFont(8.5f, FontStyle.Regular);
        badgeFont = Theme.CreateFont(8.25f, FontStyle.Bold);
        timerFont = Theme.CreateMonoFont(9.25f, FontStyle.Bold);

        SyncAccessibility();
    }

    public void SetContent(string title, string subtitle, string shortcut, GlyphKind glyph, bool recording = false, string? timer = null)
    {
        Title = title;
        Subtitle = subtitle;
        ShortcutText = shortcut;
        Glyph = glyph;
        IsRecording = recording;
        TimerText = timer;
        SyncAccessibility();
        Invalidate();
    }

    private void SyncAccessibility()
    {
        string suffix = IsRecording && !string.IsNullOrEmpty(TimerText) ? TimerText : ShortcutText;
        Text = $"{Title} · {suffix}";
        AccessibleName = $"{Title} ({suffix})";
        AccessibleDescription = Subtitle;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
        pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        pressed = false;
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            hovered = false;
            pressed = false;
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float s = DeviceDpi / 96f;
        Color outerBg = Parent?.BackColor ?? Theme.Canvas;
        using (var clear = new SolidBrush(outerBg))
            g.FillRectangle(clear, ClientRectangle);

        float pad = Math.Max(1f, 1.5f * s);
        var card = new RectangleF(pad, pad, Width - pad * 2f - 1f, Height - pad * 2f - 1f);
        float radius = 11f * s;

        Color bg, border, titleColor, subtitleColor, iconBg, iconColor, pillBg, pillBorder, pillText;

        if (!Enabled)
        {
            bg = Theme.SurfaceDisabled;
            border = Theme.BorderSubtle;
            titleColor = Theme.InkDisabled;
            subtitleColor = Color.FromArgb(72, 88, 112);
            iconBg = Color.FromArgb(20, 30, 46);
            iconColor = Theme.InkDisabled;
            pillBg = Theme.Canvas;
            pillBorder = Theme.BorderSubtle;
            pillText = Theme.InkDisabled;
        }
        else if (IsRecording)
        {
            bg = pressed ? Theme.CoralSurfacePressed : hovered ? Theme.CoralSurfaceHover : Theme.CoralSurface;
            border = hovered ? Theme.Coral : Theme.CoralBorder;
            titleColor = Theme.CoralBright;
            subtitleColor = Color.FromArgb(228, 178, 186);
            iconBg = Color.FromArgb(84, 34, 48);
            iconColor = Theme.Coral;
            pillBg = Color.FromArgb(34, 15, 22);
            pillBorder = Theme.CoralBorder;
            pillText = Theme.CoralBright;
        }
        else if (IsPrimary)
        {
            bg = pressed ? Theme.MintPressed : hovered ? Theme.MintHover : Theme.Mint;
            border = pressed ? Theme.MintPressed : hovered ? Color.FromArgb(164, 250, 217) : Theme.Mint;
            titleColor = Theme.MintInk;
            subtitleColor = Color.FromArgb(22, 54, 62);
            iconBg = Color.FromArgb(36, 8, 21, 27);
            iconColor = Theme.MintInk;
            pillBg = Theme.KeycapPrimaryBg;
            pillBorder = Color.FromArgb(60, 8, 21, 27);
            pillText = Theme.Mint;
        }
        else
        {
            bg = pressed ? Theme.SurfacePressed : hovered ? Theme.SurfaceHover : Theme.Surface;
            border = hovered ? Theme.BorderStrong : Theme.Border;
            titleColor = Theme.Ink;
            subtitleColor = Theme.InkSecondary;
            iconBg = hovered ? Color.FromArgb(42, 60, 88) : Theme.SurfaceElevated;
            iconColor = Theme.Mint;
            pillBg = Theme.KeycapBg;
            pillBorder = hovered ? Theme.BorderStrong : Theme.BorderSubtle;
            pillText = Theme.InkSecondary;
        }

        using (var fill = new SolidBrush(bg))
            g.FillRoundedRectangle(fill, card, radius);

        using (var pen = new Pen(border, Math.Max(1f, s)))
            g.DrawRoundedRectangle(pen, card, radius);

        // Subtle top highlight on primary button for crispness
        if (Enabled && IsPrimary && !pressed)
        {
            using var sheen = new Pen(Color.FromArgb(75, 255, 255, 255), Math.Max(1f, s));
            g.DrawLine(sheen, card.Left + radius, card.Top + 1f, card.Right - radius, card.Top + 1f);
        }

        // Keyboard focus ring (follows Windows ShowFocusCues for keyboard navigation)
        if (Focused && ShowFocusCues && Enabled)
        {
            Color ringColor = IsPrimary ? Theme.MintInk : IsRecording ? Theme.CoralBright : Theme.FocusRing;
            using var focusPen = new Pen(ringColor, Math.Max(1.75f, 1.75f * s));
            var focusRect = RectangleF.Inflate(card, -2f * s, -2f * s);
            g.DrawRoundedRectangle(focusPen, focusRect, Math.Max(4f, radius - 2f * s));
        }

        // Left icon tile
        float iconTileSize = 36f * s;
        var iconTile = new RectangleF(
            card.Left + 13f * s,
            card.Top + (card.Height - iconTileSize) / 2f,
            iconTileSize,
            iconTileSize);
        using (var tileBrush = new SolidBrush(iconBg))
            g.FillRoundedRectangle(tileBrush, iconTile, 9f * s);

        float glyphSize = 16f * s;
        var glyphRect = new RectangleF(
            iconTile.Left + (iconTile.Width - glyphSize) / 2f,
            iconTile.Top + (iconTile.Height - glyphSize) / 2f,
            glyphSize,
            glyphSize);
        Shapes.DrawGlyph(g, Glyph, glyphRect, iconColor, Math.Max(1.6f, 1.75f * s));

        // Right shortcut / timer pill
        string badgeLabel = IsRecording && !string.IsNullOrEmpty(TimerText) ? TimerText : ShortcutText;
        Font activeBadgeFont = IsRecording && !string.IsNullOrEmpty(TimerText) ? timerFont : badgeFont;
        var badgeTextSize = TextRenderer.MeasureText(g, badgeLabel, activeBadgeFont,
            new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        float pillW = badgeTextSize.Width + 18f * s;
        float pillH = 25f * s;
        var pillRect = new RectangleF(
            card.Right - 13f * s - pillW,
            card.Top + (card.Height - pillH) / 2f,
            pillW,
            pillH);

        using (var pillFill = new SolidBrush(pillBg))
            g.FillRoundedRectangle(pillFill, pillRect, 6.5f * s);
        using (var pillPen = new Pen(pillBorder, Math.Max(1f, s)))
            g.DrawRoundedRectangle(pillPen, pillRect, 6.5f * s);

        TextRenderer.DrawText(g, badgeLabel, activeBadgeFont, Rectangle.Round(pillRect), pillText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        // Middle title + subtitle
        int textLeft = (int)Math.Round(iconTile.Right + 13f * s);
        int textRight = (int)Math.Round(pillRect.Left - 12f * s);
        int textWidth = Math.Max(40, textRight - textLeft);

        int titleH = TextRenderer.MeasureText(g, "Ag", titleFont, new Size(textWidth, 100), TextFormatFlags.NoPadding).Height;
        int subH = TextRenderer.MeasureText(g, "Ag", subtitleFont, new Size(textWidth, 100), TextFormatFlags.NoPadding).Height;
        int stackGap = (int)Math.Round(2f * s);
        int totalTextH = titleH + stackGap + subH;
        int startY = (int)Math.Round(card.Top + (card.Height - totalTextH) / 2f);

        TextRenderer.DrawText(g, Title, titleFont,
            new Rectangle(textLeft, startY, textWidth, titleH + 2), titleColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, Subtitle, subtitleFont,
            new Rectangle(textLeft, startY + titleH + stackGap, textWidth, subH + 2), subtitleColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            titleFont.Dispose();
            subtitleFont.Dispose();
            badgeFont.Dispose();
            timerFont.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal class BlikButton : Button
{
    private readonly Font labelFont;
    private readonly Font badgeFont;
    private bool hovered;
    private bool pressed;

    public BlikButtonVariant Variant { get; set; }
    public GlyphKind? Glyph { get; set; }
    public string? ShortcutText { get; set; }
    public Color OuterBackground { get; set; } = Theme.Canvas;

    public BlikButton(string text, BlikButtonVariant variant = BlikButtonVariant.Secondary,
        GlyphKind? glyph = null, string? shortcutText = null, Color? outerBackground = null)
    {
        Text = text;
        Variant = variant;
        Glyph = glyph;
        ShortcutText = shortcutText;
        OuterBackground = outerBackground ?? Theme.Canvas;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        TabStop = true;

        labelFont = Theme.CreateFont(9.5f, variant == BlikButtonVariant.Primary ? FontStyle.Bold : FontStyle.Regular);
        badgeFont = Theme.CreateFont(7.75f, FontStyle.Bold);

        AccessibleName = string.IsNullOrEmpty(shortcutText) ? text : $"{text} ({shortcutText})";
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
        pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        pressed = false;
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            hovered = false;
            pressed = false;
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float s = DeviceDpi / 96f;
        using (var clear = new SolidBrush(OuterBackground))
            g.FillRectangle(clear, ClientRectangle);

        float pad = Math.Max(1f, s);
        var rect = new RectangleF(pad, pad, Width - pad * 2f - 1f, Height - pad * 2f - 1f);
        float radius = 8.5f * s;

        Color bg, border, fg, iconColor, pillBg, pillText;

        if (!Enabled)
        {
            bg = Theme.SurfaceDisabled;
            border = Theme.BorderSubtle;
            fg = Theme.InkDisabled;
            iconColor = Theme.InkDisabled;
            pillBg = Theme.Canvas;
            pillText = Theme.InkDisabled;
        }
        else
        {
            switch (Variant)
            {
                case BlikButtonVariant.Primary:
                    bg = pressed ? Theme.MintPressed : hovered ? Theme.MintHover : Theme.Mint;
                    border = bg;
                    fg = Theme.MintInk;
                    iconColor = Theme.MintInk;
                    pillBg = Theme.KeycapPrimaryBg;
                    pillText = Theme.Mint;
                    break;
                case BlikButtonVariant.Ghost:
                    bg = pressed ? Theme.SurfacePressed : hovered ? Theme.SurfaceElevated : Theme.Surface;
                    border = hovered ? Theme.BorderStrong : Theme.Border;
                    fg = hovered ? Theme.Ink : Theme.InkSecondary;
                    iconColor = Theme.Mint;
                    pillBg = Theme.KeycapBg;
                    pillText = Theme.InkSecondary;
                    break;
                case BlikButtonVariant.DangerGhost:
                    bg = pressed ? Theme.CoralSurfacePressed : hovered ? Theme.CoralSurface : Theme.SurfaceElevated;
                    border = hovered ? Theme.CoralBorder : Theme.Border;
                    fg = hovered ? Theme.CoralBright : Theme.InkSecondary;
                    iconColor = hovered ? Theme.CoralBright : Theme.InkSecondary;
                    pillBg = Theme.KeycapBg;
                    pillText = Theme.InkSecondary;
                    break;
                default: // Secondary
                    bg = pressed ? Theme.SurfacePressed : hovered ? Theme.SurfaceHover : Theme.SurfaceElevated;
                    border = hovered ? Theme.BorderStrong : Theme.Border;
                    fg = Theme.Ink;
                    iconColor = Theme.Mint;
                    pillBg = Theme.KeycapBg;
                    pillText = Theme.InkSecondary;
                    break;
            }
        }

        using (var fill = new SolidBrush(bg))
            g.FillRoundedRectangle(fill, rect, radius);
        using (var pen = new Pen(border, Math.Max(1f, s)))
            g.DrawRoundedRectangle(pen, rect, radius);

        if (Focused && ShowFocusCues && Enabled)
        {
            Color ring = Variant == BlikButtonVariant.Primary ? Theme.MintInk : Theme.FocusRing;
            using var focusPen = new Pen(ring, Math.Max(1.6f, 1.6f * s));
            var focusRect = RectangleF.Inflate(rect, -2f * s, -2f * s);
            g.DrawRoundedRectangle(focusPen, focusRect, Math.Max(3f, radius - 2f * s));
        }

        float glyphSize = Glyph.HasValue ? 13.5f * s : 0f;
        float glyphGap = Glyph.HasValue ? 7f * s : 0f;

        if (!string.IsNullOrEmpty(ShortcutText))
        {
            float leftX = rect.Left + 12f * s;
            if (Glyph.HasValue)
            {
                var glyphRect = new RectangleF(leftX, rect.Top + (rect.Height - glyphSize) / 2f, glyphSize, glyphSize);
                Shapes.DrawGlyph(g, Glyph.Value, glyphRect, iconColor, Math.Max(1.5f, 1.6f * s));
                leftX += glyphSize + glyphGap;
            }

            var badgeSize = TextRenderer.MeasureText(g, ShortcutText, badgeFont,
                new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            float pillW = badgeSize.Width + 14f * s;
            float pillH = 21f * s;
            var pillRect = new RectangleF(rect.Right - 9f * s - pillW, rect.Top + (rect.Height - pillH) / 2f, pillW, pillH);

            using (var pillFill = new SolidBrush(pillBg))
                g.FillRoundedRectangle(pillFill, pillRect, 5.5f * s);

            TextRenderer.DrawText(g, ShortcutText, badgeFont, Rectangle.Round(pillRect), pillText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int textW = Math.Max(20, (int)Math.Round(pillRect.Left - leftX - 6f * s));
            TextRenderer.DrawText(g, Text, labelFont,
                new Rectangle((int)Math.Round(leftX), (int)Math.Round(rect.Top), textW, (int)Math.Round(rect.Height)),
                fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            return;
        }

        if (!Glyph.HasValue)
        {
            var textBounds = Rectangle.Round(RectangleF.Inflate(rect, -8f * s, 0));
            TextRenderer.DrawText(g, Text, labelFont, textBounds, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            return;
        }

        // Centered icon + text layout
        var textSize = TextRenderer.MeasureText(g, Text, labelFont,
            new Size(Math.Max(20, Width - 16), Height), TextFormatFlags.NoPadding);
        float totalW = glyphSize + glyphGap + textSize.Width;
        float startX = rect.Left + Math.Max(8f * s, (rect.Width - totalW) / 2f);

        if (Glyph.HasValue)
        {
            var glyphRect = new RectangleF(startX, rect.Top + (rect.Height - glyphSize) / 2f, glyphSize, glyphSize);
            Shapes.DrawGlyph(g, Glyph.Value, glyphRect, iconColor, Math.Max(1.5f, 1.6f * s));
            startX += glyphSize + glyphGap;
        }

        int availW = Math.Max(10, (int)Math.Round(rect.Right - 8f * s - startX));
        TextRenderer.DrawText(g, Text, labelFont,
            new Rectangle((int)Math.Round(startX), (int)Math.Round(rect.Top), availW, (int)Math.Round(rect.Height)),
            fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            labelFont.Dispose();
            badgeFont.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal sealed class DarkComboBox : ComboBox
{
    private const int WM_PAINT = 0x000F;
    private const int WM_PRINT = 0x0317;
    private const int WM_PRINTCLIENT = 0x0318;
    private bool hovered;
    private bool droppedDown;

    public Color OuterBackground { get; set; } = Theme.Surface;

    public DarkComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        BackColor = Theme.InputBg;
        ForeColor = Theme.Ink;
        ItemHeight = 26;
        IntegralHeight = false;
        MaxDropDownItems = 8;
        Cursor = Cursors.Hand;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ItemHeight = (int)Math.Round(26 * DeviceDpi / 96f);
        try { SetWindowTheme(Handle, "DarkMode_CFD", null); } catch { }
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ItemHeight = (int)Math.Round(26 * DeviceDpi / 96f);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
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

    protected override void OnDropDown(EventArgs e)
    {
        base.OnDropDown(e);
        droppedDown = true;
        Invalidate();
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        base.OnDropDownClosed(e);
        droppedDown = false;
        Invalidate();
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count) return;

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        bool inEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
        float s = DeviceDpi / 96f;

        Color bg = inEdit ? Theme.InputBg : selected ? Theme.MintSelection : Theme.Surface;
        using (var bgBrush = new SolidBrush(bg))
            e.Graphics.FillRectangle(bgBrush, e.Bounds);

        if (!inEdit && selected)
        {
            using var accent = new SolidBrush(Theme.Mint);
            e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + (int)Math.Round(4 * s),
                Math.Max(2, (int)Math.Round(3 * s)), e.Bounds.Height - (int)Math.Round(8 * s));
        }

        string text = GetItemText(Items[e.Index]) ?? string.Empty;
        var textBounds = new Rectangle(
            e.Bounds.Left + (int)Math.Round(10 * s),
            e.Bounds.Top,
            Math.Max(10, e.Bounds.Width - (int)Math.Round(16 * s)),
            e.Bounds.Height);

        TextRenderer.DrawText(e.Graphics, text, Font, textBounds,
            Enabled ? (selected && !inEdit ? Theme.Ink : Theme.Ink) : Theme.InkDisabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WM_PAINT)
        {
            using var g = Graphics.FromHwnd(Handle);
            PaintControl(g);
        }
        else if ((m.Msg == WM_PRINT || m.Msg == WM_PRINTCLIENT) && m.WParam != IntPtr.Zero)
        {
            using var g = Graphics.FromHdc(m.WParam);
            PaintControl(g);
        }
    }

    private void PaintControl(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float s = DeviceDpi / 96f;
        using (var outer = new SolidBrush(OuterBackground))
            g.FillRectangle(outer, 0, 0, Width, Height);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        float radius = 8f * s;

        Color fill = !Enabled ? Theme.SurfaceDisabled : (hovered || droppedDown) ? Color.FromArgb(18, 28, 45) : Theme.InputBg;
        Color border = !Enabled ? Theme.BorderSubtle : (Focused || droppedDown) ? Theme.Mint : hovered ? Theme.BorderStrong : Theme.Border;

        using (var fillBrush = new SolidBrush(fill))
            g.FillRoundedRectangle(fillBrush, rect, radius);

        float borderWidth = (Focused || droppedDown) && Enabled ? Math.Max(1.5f, 1.5f * s) : Math.Max(1f, s);
        using (var pen = new Pen(border, borderWidth))
            g.DrawRoundedRectangle(pen, rect, radius);

        string displayText = SelectedIndex >= 0 ? (GetItemText(SelectedItem) ?? string.Empty) : string.Empty;
        int rightReserve = (int)Math.Round(30 * s);
        var textRect = new Rectangle(
            (int)Math.Round(11 * s),
            0,
            Math.Max(10, Width - (int)Math.Round(11 * s) - rightReserve),
            Height);

        TextRenderer.DrawText(g, displayText, Font, textRect, Enabled ? Theme.Ink : Theme.InkDisabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        float chevronSize = 11f * s;
        var chevronRect = new RectangleF(
            Width - 11f * s - chevronSize,
            (Height - chevronSize) / 2f,
            chevronSize,
            chevronSize);
        Shapes.DrawGlyph(g, GlyphKind.ChevronDown, chevronRect,
            !Enabled ? Theme.InkDisabled : (Focused || droppedDown) ? Theme.Mint : Theme.InkSecondary,
            Math.Max(1.6f, 1.7f * s));
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);
}

internal sealed class DarkToggleCheckBox : CheckBox
{
    private bool hovered;

    public Color OuterBackground { get; set; } = Theme.Surface;

    public DarkToggleCheckBox(string text, bool isChecked)
    {
        Text = text;
        Checked = isChecked;
        AutoSize = false;
        FlatStyle = FlatStyle.Flat;
        Cursor = Cursors.Hand;
        TabStop = true;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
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

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float s = DeviceDpi / 96f;
        using (var bg = new SolidBrush(OuterBackground))
            g.FillRectangle(bg, ClientRectangle);

        var rowRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (hovered && Enabled)
        {
            using var hoverBg = new SolidBrush(Color.FromArgb(27, 40, 61));
            g.FillRoundedRectangle(hoverBg, rowRect, 7f * s);
        }

        if (Focused && ShowFocusCues && Enabled)
        {
            using var focusPen = new Pen(Theme.FocusRing, Math.Max(1.4f, 1.4f * s));
            g.DrawRoundedRectangle(focusPen, RectangleF.Inflate(rowRect, -0.5f * s, -0.5f * s), 7f * s);
        }

        float trackW = 38f * s;
        float trackH = 21f * s;
        var trackRect = new RectangleF(
            Width - 6f * s - trackW,
            (Height - trackH) / 2f,
            trackW,
            trackH);

        Color trackFill = !Enabled ? Theme.SurfaceDisabled : Checked ? Theme.Mint : Theme.InputBg;
        Color trackBorder = !Enabled ? Theme.BorderSubtle : Checked ? Theme.Mint : hovered ? Theme.BorderStrong : Theme.Border;

        using (var tb = new SolidBrush(trackFill))
            g.FillRoundedRectangle(tb, trackRect, trackH / 2f);
        using (var tp = new Pen(trackBorder, Math.Max(1f, s)))
            g.DrawRoundedRectangle(tp, trackRect, trackH / 2f);

        float knobPad = 3f * s;
        float knobSize = trackH - knobPad * 2f;
        float knobX = Checked ? trackRect.Right - knobPad - knobSize : trackRect.Left + knobPad;
        var knobRect = new RectangleF(knobX, trackRect.Top + knobPad, knobSize, knobSize);

        Color knobColor = !Enabled ? Theme.InkDisabled : Checked ? Theme.MintInk : Theme.InkSecondary;
        using (var kb = new SolidBrush(knobColor))
            g.FillEllipse(kb, knobRect);

        var textRect = new Rectangle(
            (int)Math.Round(6 * s),
            0,
            Math.Max(20, (int)Math.Round(trackRect.Left - 14f * s)),
            Height);

        TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? Theme.Ink : Theme.InkDisabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkMenuColorTable())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var bg = new SolidBrush(Theme.Surface);
        e.Graphics.FillRectangle(bg, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        var rect = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(Theme.MintSelection);
        e.Graphics.FillRoundedRectangle(brush, rect, 5);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = !e.Item.Enabled ? Theme.InkDisabled : e.Item.Selected ? Theme.Ink : Theme.Ink;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        using var pen = new Pen(Theme.BorderSubtle);
        e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
    }

    private sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => Theme.MintSelection;
        public override Color SeparatorDark => Theme.BorderSubtle;
        public override Color SeparatorLight => Theme.BorderSubtle;
    }
}
