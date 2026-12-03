using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Blik;

internal sealed class Dashboard : Form
{
    private const int BaseWidth = 940;
    private const int BaseHeight = 668;
    private static readonly Color LongDockBg = Color.FromArgb(19, 36, 48);

    private readonly string folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Blik");
    private readonly List<Font> ownedFonts = [];
    private readonly DarkComboBox display;
    private readonly DarkComboBox fps;
    private readonly DarkToggleCheckBox cursor;
    private readonly DarkToggleCheckBox autoCopy;
    private readonly Label status;
    private readonly Label shortcutHint;
    private readonly Label recentHeading;
    private readonly Label recent;
    private readonly Label longHeading;
    private readonly Label longMeta;
    private readonly ActionCardButton regionShotButton;
    private readonly ActionCardButton screenShotButton;
    private readonly ActionCardButton videoButton;
    private readonly ActionCardButton longShotButton;
    private readonly BlikButton folderButton;
    private readonly BlikButton audioButton;
    private AudioInput? audioInput;
    private readonly BlikButton openLatest;
    private readonly BlikButton copyLatest;
    private readonly BlikButton nextButton;
    private readonly BlikButton saveLong;
    private readonly BlikButton cancelLong;
    private readonly NotifyIcon tray;
    private readonly Icon appIcon = CreateAppIcon();
    private readonly Icon recordingIcon = CreateRecordingIcon();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
    private readonly Stopwatch elapsed = new();
    private Process? recording;
    private bool stopping;
    private bool busy;
    private bool inBackground;
    private bool minimizesToTray = WindowsSettings.MinimizesToTray;
    private bool exitAfterRecording;
    private ScrollCapture? scroll;
    private CaptureFeedback? captureFeedback;
    private CaptureOutline? captureOutline;
    private Rectangle scrollArea;
    private string? latest;
    private string? latestImage;
    private Keys[] shortcuts = ShortcutSettings.Load();
    private readonly Dictionary<int, ToolStripMenuItem> shortcutMenuItems = [];
    private bool shortcutsAvailable = true;
    private StatusTone statusTone = StatusTone.Idle;

    public Dashboard()
    {
        SuspendLayout();

        Text = "Blik";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(BaseWidth, BaseHeight);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = OwnFont(Theme.CreateFont(9.5f));
        BackColor = Theme.Canvas;
        ForeColor = Theme.Ink;
        DoubleBuffered = true;
        Icon = appIcon;

        // Header
        AddLabel("BLIK", 70, 22, 76, 32, 15f, Theme.Ink, true);
        AddLabel(T("Header", AppUpdates.Current.ToString(3)),
            162, 24, 306, 28, 9.5f, Theme.InkSubtle);
        folderButton = AddButton(T("OpenFolder"), 776, 21, 136, 34, () =>
        {
            Directory.CreateDirectory(folder);
            Open(folder);
            return Task.CompletedTask;
        }, BlikButtonVariant.Ghost, GlyphKind.Folder, outerBg: Theme.Canvas);

        var updateButton = AddButton(T("Updates"), 478, 21, 142, 34, CheckUpdates,
            BlikButtonVariant.Ghost, outerBg: Theme.Canvas);
        var shortcutsButton = AddButton(T("ShortcutsButton"), 630, 21, 136, 34, EditShortcuts,
            BlikButtonVariant.Ghost, outerBg: Theme.Canvas);

        // Hero Card
        AddLabel(T("HeroTitle"), 52, 92, 515, 44, 23f, Theme.Ink, true, Theme.Surface);
        AddLabel(T("HeroSubtitle"), 54, 140, 510, 24, 10f, Theme.InkSecondary, false, Theme.Surface);

        // Left Column: Capture Actions
        AddLabel(T("CaptureHeading"), 28, 208, 210, 24, 11.5f, Theme.Ink, true);
        shortcutHint = AddLabel(T("ShortcutsActive"), 280, 209, 280, 22, 8.5f, Theme.InkSubtle,
            align: ContentAlignment.MiddleRight);

        regionShotButton = AddActionCard(
            T("RegionScreenshot"),
            T("RegionSubtitle"),
            ShortcutText(1),
            GlyphKind.Crop,
            28, 240, 532, 62,
            () => Screenshot(true),
            isPrimary: true);

        screenShotButton = AddActionCard(
            T("ScreenScreenshot"),
            T("ScreenSubtitle"),
            ShortcutText(2),
            GlyphKind.Monitor,
            28, 312, 532, 58,
            () => Screenshot(false));

        videoButton = AddActionCard(
            T("StartRecording"),
            T("RecordingSubtitle"),
            ShortcutText(3),
            GlyphKind.Video,
            28, 380, 532, 58,
            ToggleRecord);

        longShotButton = AddActionCard(
            T("LongScreenshot"),
            T("LongSubtitle"),
            ShortcutText(4),
            GlyphKind.LongShot,
            28, 448, 532, 58,
            StartLong);

        // Right Column: Settings Card
        AddLabel(T("Settings"), 600, 224, 115, 26, 11.5f, Theme.Ink, true, Theme.Surface);
        var windowsButton = AddButton("App", 721, 221, 85, 32, EditWindows,
            BlikButtonVariant.Ghost, outerBg: Theme.Surface);
        windowsButton.AccessibleName = T("AppSettings");
        audioButton = AddButton(T("AudioOff"), 814, 221, 78, 32, EditAudio,
            BlikButtonVariant.Secondary, outerBg: Theme.Surface);
        AddLabel(T("CaptureArea"), 600, 270, 292, 20, 9f, Theme.InkSecondary, true, Theme.Surface);
        display = AddCombo(600, 293, 292, T("CaptureArea"));
        display.Items.Add(T("SelectArea"));
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
            display.Items.Add(T("ScreenNumber", i + 1, screens[i].Bounds.Width, screens[i].Bounds.Height) +
                (screens[i].Primary ? T("Primary") : ""));
        display.Items.Add(T("AllScreens"));
        display.SelectedIndex = 0;

        AddLabel(T("FrameRate"), 600, 341, 292, 20, 9f, Theme.InkSecondary, true, Theme.Surface);
        fps = AddCombo(600, 364, 292, T("FrameRate"));
        fps.Items.AddRange(["15 fps", "30 fps", "60 fps"]);
        fps.SelectedIndex = 1;

        cursor = AddToggle(T("ShowCursor"), 594, 422, 304, 34, true);
        autoCopy = AddToggle(T("CopyPng"), 594, 460, 304, 34, true);

        // Bottom Contextual Dock: Long Screenshot Session
        longHeading = AddLabel(T("LongActive"), 48, 536, 272, 16, 7.75f, Theme.Mint, true, LongDockBg);
        longMeta = AddLabel(T("InitialSlice"), 48, 554, 272, 26, 10f, Theme.Ink, true, LongDockBg);
        longMeta.AutoEllipsis = true;

        nextButton = AddButton(T("AddSlice"), 332, 540, 248, 36, NextLong,
            BlikButtonVariant.Primary, GlyphKind.Plus, ShortcutText(5), LongDockBg);
        saveLong = AddButton(T("Save"), 590, 540, 186, 36, FinishLong,
            BlikButtonVariant.Secondary, GlyphKind.Check, ShortcutText(6), LongDockBg);
        cancelLong = AddButton(T("Cancel"), 786, 540, 108, 36, () =>
        {
            EndLong();
            Say(T("LongCancelled"), StatusTone.Idle);
            return Task.CompletedTask;
        }, BlikButtonVariant.DangerGhost, GlyphKind.Close, outerBg: LongDockBg);

        // Bottom Contextual Dock: Recent File
        recentHeading = AddLabel(T("RecentFile"), 96, 536, 490, 16, 7.75f, Theme.InkSubtle, true, Theme.Surface);
        recent = AddLabel(T("NoRecordings"), 96, 554, 496, 26, 10f, Theme.InkSecondary, true, Theme.Surface);
        recent.AutoEllipsis = true;

        openLatest = AddButton(T("OpenFile"), 610, 540, 126, 36, () =>
        {
            if (latest != null) Open(latest);
            return Task.CompletedTask;
        }, BlikButtonVariant.Secondary, GlyphKind.OpenExternal, outerBg: Theme.Surface);

        copyLatest = AddButton(T("CopyImage"), 746, 540, 148, 36, async () =>
        {
            if (latestImage == null) return;
            using var png = new Bitmap(latestImage);
            await CopyImage(png);
            Say(T("ImageCopied"), StatusTone.Success);
        }, BlikButtonVariant.Secondary, GlyphKind.Copy, outerBg: Theme.Surface);

        // Status Bar
        status = AddLabel(T("Ready"), 64, 613, 696, 28, 9.25f, Theme.InkSecondary, false, Theme.InputBg);
        status.AutoEllipsis = true;
        AddLabel(T("DocumentsPath"), 766, 613, 130, 28, 8.5f, Theme.InkSubtle, false, Theme.InputBg,
            ContentAlignment.MiddleRight);

        // Logical Keyboard Tab Order
        regionShotButton.TabIndex = 0;
        screenShotButton.TabIndex = 1;
        videoButton.TabIndex = 2;
        longShotButton.TabIndex = 3;
        nextButton.TabIndex = 4;
        saveLong.TabIndex = 5;
        cancelLong.TabIndex = 6;
        display.TabIndex = 7;
        fps.TabIndex = 8;
        cursor.TabIndex = 9;
        autoCopy.TabIndex = 10;
        openLatest.TabIndex = 11;
        copyLatest.TabIndex = 12;
        folderButton.TabIndex = 13;
        shortcutsButton.TabIndex = 14;
        audioButton.TabIndex = 15;
        updateButton.TabIndex = 16;
        windowsButton.TabIndex = 17;

        ResumeLayout(false);

        // Tray Menu
        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            Font = OwnFont(Theme.CreateFont(9.5f)),
            BackColor = Theme.Surface,
            ForeColor = Theme.Ink
        };
        menu.Items.Add(new ToolStripMenuItem(T("ShowBlik"), null, (_, _) => ShowDashboard()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(T("RegionScreenshot"), null, async (_, _) => await Run(() => Screenshot(true)))
            { ShortcutKeyDisplayString = ShortcutText(1) });
        menu.Items.Add(new ToolStripMenuItem(T("ToggleRecording"), null, async (_, _) => await Run(ToggleRecord))
            { ShortcutKeyDisplayString = ShortcutText(3) });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(T("AddSlice"), null, async (_, _) => await Run(NextLong))
            { ShortcutKeyDisplayString = ShortcutText(5) });
        menu.Items.Add(new ToolStripMenuItem(T("SaveLong"), null, async (_, _) => await Run(FinishLong))
            { ShortcutKeyDisplayString = ShortcutText(6) });

        shortcutMenuItems.Add(1, (ToolStripMenuItem)menu.Items[2]);
        shortcutMenuItems.Add(3, (ToolStripMenuItem)menu.Items[3]);
        shortcutMenuItems.Add(5, (ToolStripMenuItem)menu.Items[5]);
        shortcutMenuItems.Add(6, (ToolStripMenuItem)menu.Items[6]);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(T("AppSettingsMenu"), null, async (_, _) =>
        {
            ShowDashboard();
            await Run(EditWindows);
        }));
        menu.Items.Add(new ToolStripMenuItem(T("ExitBlik"), null, (_, _) =>
        {
            if (!busy || recording != null) Close();
        }));

        tray = new NotifyIcon { Icon = appIcon, Text = "Blik", Visible = true, ContextMenuStrip = menu };
        tray.DoubleClick += (_, _) => ShowDashboard();
        timer.Tick += (_, _) => UpdateRecording();

        UpdateDockVisibility();
        RefreshRecent();
    }

    private Font OwnFont(Font font)
    {
        ownedFonts.Add(font);
        return font;
    }

    private Label AddLabel(string text, int x, int y, int w, int h, float size,
        Color color, bool bold = false, Color? background = null,
        ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        var label = new Label
        {
            Text = text,
            Bounds = new Rectangle(x, y, w, h),
            ForeColor = color,
            BackColor = background ?? Theme.Canvas,
            TextAlign = align,
            UseMnemonic = false,
            Font = OwnFont(Theme.CreateFont(size, bold ? FontStyle.Bold : FontStyle.Regular))
        };
        Controls.Add(label);
        return label;
    }

    private ActionCardButton AddActionCard(string title, string subtitle, string shortcut, GlyphKind glyph,
        int x, int y, int w, int h, Func<Task> click, bool isPrimary = false)
    {
        var button = new ActionCardButton(title, subtitle, shortcut, glyph, isPrimary)
        {
            Bounds = new Rectangle(x, y, w, h)
        };
        button.Click += async (_, _) => await Run(click);
        Controls.Add(button);
        return button;
    }

    private BlikButton AddButton(string text, int x, int y, int w, int h, Func<Task> click,
        BlikButtonVariant variant = BlikButtonVariant.Secondary, GlyphKind? glyph = null,
        string? shortcut = null, Color? outerBg = null)
    {
        var button = new BlikButton(text, variant, glyph, shortcut, outerBg ?? Theme.Canvas)
        {
            Bounds = new Rectangle(x, y, w, h)
        };
        button.Click += async (_, _) => await Run(click);
        Controls.Add(button);
        return button;
    }

    private DarkComboBox AddCombo(int x, int y, int width, string accessibleName)
    {
        var box = new DarkComboBox
        {
            Bounds = new Rectangle(x, y, width, 34),
            Font = OwnFont(Theme.CreateFont(9.5f)),
            AccessibleName = accessibleName
        };
        Controls.Add(box);
        return box;
    }

    private DarkToggleCheckBox AddToggle(string text, int x, int y, int w, int h, bool value)
    {
        var check = new DarkToggleCheckBox(text, value)
        {
            Bounds = new Rectangle(x, y, w, h),
            Font = OwnFont(Theme.CreateFont(9.5f)),
            AccessibleName = text
        };
        Controls.Add(check);
        return check;
    }

    private float ScaleX => ClientSize.Width / (float)BaseWidth;
    private float ScaleY => ClientSize.Height / (float)BaseHeight;
    private int Sx(float v) => (int)Math.Round(v * ScaleX);
    private int Sy(float v) => (int)Math.Round(v * ScaleY);
    private RectangleF Sr(float x, float y, float w, float h) => new(x * ScaleX, y * ScaleY, w * ScaleX, h * ScaleY);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float s = Math.Min(ScaleX, ScaleY);
        float borderW = Math.Max(1f, s);

        using var surfaceBrush = new SolidBrush(Theme.Surface);
        using var borderPen = new Pen(Theme.Border, borderW);
        using var subtlePen = new Pen(Theme.BorderSubtle, borderW);
        using var mintPen = new Pen(Theme.Mint, Math.Max(1.8f, 2f * s))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        // 1. Header Brand Emblem
        var logoBox = Sr(28, 22, 32, 32);
        using (var logoBg = new LinearGradientBrush(logoBox, Color.FromArgb(24, 46, 58), Color.FromArgb(18, 29, 46), 45f))
            g.FillRoundedRectangle(logoBg, logoBox, 8f * s);
        using (var logoBorder = new Pen(Theme.MintBorder, borderW))
            g.DrawRoundedRectangle(logoBorder, logoBox, 8f * s);
        Shapes.DrawGlyph(g, GlyphKind.Crop, Sr(36, 30, 16, 16), Theme.Mint, Math.Max(1.8f, 1.9f * s));

        // Subtle divider between BLIK and subtitle
        g.DrawLine(subtlePen, 152f * ScaleX, 28f * ScaleY, 152f * ScaleX, 48f * ScaleY);

        // 2. Hero Card
        var heroRect = Sr(28, 72, 884, 118);
        g.FillRoundedRectangle(surfaceBrush, heroRect, 14f * s);
        g.DrawRoundedRectangle(borderPen, heroRect, 14f * s);
        DrawHeroGraphic(g, s);

        // 3. Settings Card
        var settingsRect = Sr(580, 208, 332, 298);
        g.FillRoundedRectangle(surfaceBrush, settingsRect, 14f * s);
        g.DrawRoundedRectangle(borderPen, settingsRect, 14f * s);
        g.DrawLine(subtlePen, 600f * ScaleX, 258f * ScaleY, 892f * ScaleX, 258f * ScaleY);
        g.DrawLine(subtlePen, 600f * ScaleX, 412f * ScaleY, 892f * ScaleX, 412f * ScaleY);

        // 4. Contextual Bottom Dock Card (Recent File or Active Long Capture)
        var dockRect = Sr(28, 524, 884, 68);
        if (scroll != null)
        {
            using var dockFill = new SolidBrush(LongDockBg);
            using var dockBorder = new Pen(Theme.MintBorder, borderW);
            g.FillRoundedRectangle(dockFill, dockRect, 14f * s);
            g.DrawRoundedRectangle(dockBorder, dockRect, 14f * s);

            using var accentBar = new SolidBrush(Theme.Mint);
            g.FillRoundedRectangle(accentBar, Sr(35, 536, 4, 44), 2f * s);
        }
        else
        {
            g.FillRoundedRectangle(surfaceBrush, dockRect, 14f * s);
            g.DrawRoundedRectangle(borderPen, dockRect, 14f * s);
            DrawRecentBadge(g, s);
        }

        // 5. Recessed Status Bar
        var statusRect = Sr(28, 608, 884, 38);
        using (var statusBg = new SolidBrush(Theme.InputBg))
            g.FillRoundedRectangle(statusBg, statusRect, 10f * s);
        g.DrawRoundedRectangle(subtlePen, statusRect, 10f * s);

        // Status indicator dot
        Color dotColor = statusTone switch
        {
            StatusTone.Recording => Theme.Coral,
            StatusTone.Error => Theme.Coral,
            StatusTone.Warning => Theme.Amber,
            StatusTone.Success => Theme.Mint,
            StatusTone.Active => Theme.Mint,
            _ => Color.FromArgb(88, 178, 152)
        };
        var dotRect = Sr(45, 623, 8, 8);
        if (statusTone is StatusTone.Recording or StatusTone.Active or StatusTone.Success)
        {
            using var halo = new SolidBrush(Color.FromArgb(60, dotColor));
            g.FillEllipse(halo, RectangleF.Inflate(dotRect, 3.5f * s, 3.5f * s));
        }
        using (var dotBrush = new SolidBrush(dotColor))
            g.FillEllipse(dotBrush, dotRect);
    }

    private void DrawHeroGraphic(Graphics g, float s)
    {
        var frame = Sr(586, 84, 310, 94);
        using (var gradient = new LinearGradientBrush(frame,
            Color.FromArgb(20, 48, 61), Color.FromArgb(15, 25, 42), 20f))
            g.FillRoundedRectangle(gradient, frame, 10f * s);
        using (var framePen = new Pen(Color.FromArgb(46, 78, 96), Math.Max(1f, s)))
            g.DrawRoundedRectangle(framePen, frame, 10f * s);

        // Technical viewfinder grid
        using (var gridPen = new Pen(Color.FromArgb(28, 130, 185, 200), Math.Max(1f, s)))
        {
            for (int x = 604; x < 892; x += 20)
                g.DrawLine(gridPen, x * ScaleX, 90 * ScaleY, x * ScaleX, 172 * ScaleY);
            for (int y = 98; y < 176; y += 18)
                g.DrawLine(gridPen, 594 * ScaleX, y * ScaleY, 888 * ScaleX, y * ScaleY);
        }

        // Stylized mini window
        var win = Sr(634, 96, 214, 70);
        using (var winFill = new SolidBrush(Color.FromArgb(185, 13, 21, 35)))
            g.FillRoundedRectangle(winFill, win, 7f * s);
        using (var winPen = new Pen(Color.FromArgb(62, 86, 118), Math.Max(1f, s)))
        {
            g.DrawRoundedRectangle(winPen, win, 7f * s);
            g.DrawLine(winPen, 635 * ScaleX, 111 * ScaleY, 847 * ScaleX, 111 * ScaleY);
        }

        // Mini window traffic lights
        using (var c1 = new SolidBrush(Theme.Coral))
            g.FillEllipse(c1, Sr(644, 101.5f, 4.5f, 4.5f));
        using (var c2 = new SolidBrush(Theme.Amber))
            g.FillEllipse(c2, Sr(653, 101.5f, 4.5f, 4.5f));
        using (var c3 = new SolidBrush(Theme.Mint))
            g.FillEllipse(c3, Sr(662, 101.5f, 4.5f, 4.5f));

        // Left placeholder UI lines inside mini window
        using (var barBrush = new SolidBrush(Color.FromArgb(48, 70, 96)))
        {
            g.FillRoundedRectangle(barBrush, Sr(644, 120, 26, 4), 2f * s);
            g.FillRoundedRectangle(barBrush, Sr(644, 129, 20, 4), 2f * s);
            g.FillRoundedRectangle(barBrush, Sr(644, 138, 24, 4), 2f * s);
            g.FillRoundedRectangle(barBrush, Sr(644, 147, 16, 4), 2f * s);
        }

        // Dashed Mint capture crop
        var crop = Sr(682, 118, 152, 40);
        using (var cropWash = new SolidBrush(Color.FromArgb(24, 94, 235, 182)))
            g.FillRectangle(cropWash, crop);
        using (var dashPen = new Pen(Theme.Mint, Math.Max(1.2f, 1.3f * s)) { DashStyle = DashStyle.Dash })
            g.DrawRectangle(dashPen, crop.X, crop.Y, crop.Width, crop.Height);

        // Crisp solid Mint corner ticks on the crop
        using var cornerPen = new Pen(Theme.MintHover, Math.Max(2f, 2f * s));
        float cl = 7f * s;
        g.DrawLines(cornerPen, [new PointF(crop.Left, crop.Top + cl), new PointF(crop.Left, crop.Top), new PointF(crop.Left + cl, crop.Top)]);
        g.DrawLines(cornerPen, [new PointF(crop.Right - cl, crop.Top), new PointF(crop.Right, crop.Top), new PointF(crop.Right, crop.Top + cl)]);
        g.DrawLines(cornerPen, [new PointF(crop.Right, crop.Bottom - cl), new PointF(crop.Right, crop.Bottom), new PointF(crop.Right - cl, crop.Bottom)]);
        g.DrawLines(cornerPen, [new PointF(crop.Left + cl, crop.Bottom), new PointF(crop.Left, crop.Bottom), new PointF(crop.Left, crop.Bottom - cl)]);

        // Smooth waveform curve inside crop
        using var wavePen = new Pen(Theme.Mint, Math.Max(1.8f, 1.9f * s))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawCurve(wavePen,
        [
            new PointF(692 * ScaleX, 148 * ScaleY),
            new PointF(718 * ScaleX, 132 * ScaleY),
            new PointF(744 * ScaleX, 144 * ScaleY),
            new PointF(776 * ScaleX, 127 * ScaleY),
            new PointF(804 * ScaleX, 139 * ScaleY),
            new PointF(824 * ScaleX, 130 * ScaleY)
        ], 0.35f);
    }

    private void DrawRecentBadge(Graphics g, float s)
    {
        var badgeRect = Sr(46, 540, 38, 36);
        bool isVideo = latest != null && latest.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase);
        bool hasFile = latest != null;

        Color bg = !hasFile ? Theme.InputBg : isVideo ? Color.FromArgb(48, 28, 42) : Color.FromArgb(20, 46, 48);
        Color border = !hasFile ? Theme.BorderSubtle : isVideo ? Theme.CoralBorder : Theme.MintBorder;
        Color fg = !hasFile ? Theme.InkSubtle : isVideo ? Theme.CoralBright : Theme.Mint;
        string label = !hasFile ? "—" : isVideo ? "MP4" : "PNG";

        using (var fill = new SolidBrush(bg))
            g.FillRoundedRectangle(fill, badgeRect, 8f * s);
        using (var pen = new Pen(border, Math.Max(1f, s)))
            g.DrawRoundedRectangle(pen, badgeRect, 8f * s);

        using var tagFont = Theme.CreateFont(7.75f, FontStyle.Bold);
        TextRenderer.DrawText(g, label, tagFont, Rectangle.Round(badgeRect), fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private async Task Run(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        try { await action(); }
        catch (Exception ex)
        {
            ShowDashboard();
            Say(ex.Message, StatusTone.Error);
        }
        finally { busy = false; }
    }

    private async Task<Rectangle?> SelectArea(bool region)
    {
        int selected = display.SelectedIndex;
        captureFeedback?.Dismiss();
        Hide();
        await Task.Delay(170);
        if (!region && selected > 0)
        {
            var screens = Screen.AllScreens;
            return selected <= screens.Length ? screens[selected - 1].Bounds : SystemInformation.VirtualScreen;
        }
        using var picker = new RegionPicker();
        if (picker.ShowDialog() == DialogResult.OK)
        {
            await Task.Delay(150);
            return picker.Area;
        }
        if (!inBackground) ShowDashboard();
        return null;
    }

    private async Task Screenshot(bool region)
    {
        if (recording != null || scroll != null) return;
        captureFeedback?.Dismiss();
        Rectangle? area;
        if (region) area = await SelectArea(true);
        else
        {
            int selected = display.SelectedIndex;
            var screens = Screen.AllScreens;
            area = selected == 0 ? Screen.FromPoint(Cursor.Position).Bounds
                : selected <= screens.Length ? screens[selected - 1].Bounds : SystemInformation.VirtualScreen;
            Hide();
            await Task.Delay(170);
        }
        if (area == null) return;
        using var bitmap = ScreenCapture.ScreenImage(area.Value);
        if (!inBackground) ShowDashboard();
        await SaveImage(bitmap, "Screenshot");
        if (inBackground) ShowCaptureFeedback(T("ScreenshotSaved"), area: area.Value);
    }

    private async Task StartLong()
    {
        if (recording != null || scroll != null) return;
        var area = await SelectArea(true);
        if (area == null) return;
        if (area.Value.Height < 100)
            throw new InvalidOperationException(T("MinimumArea"));
        scrollArea = area.Value;
        scroll = new ScrollCapture(ScreenCapture.ScreenImage(scrollArea));
        ShowCaptureOutline(scrollArea, video: false);
        UpdateLongMeta();
        UpdateDockVisibility();
        UpdateInteractionState();
        Say(T("ScrollInstructions", ShortcutText(5), ShortcutText(6)), StatusTone.Active);

    }

    private async Task NextLong()
    {
        if (scroll == null) return;
        captureFeedback?.Dismiss();
        captureOutline?.Hide();
        Hide();
        Bitmap frame;
        try
        {
            await Task.Delay(300);
            frame = ScreenCapture.ScreenImage(scrollArea);
        }
        finally { captureOutline?.Show(); }
        string? problem;
        try { problem = scroll.Append(frame); }
        catch { frame.Dispose(); throw; }
        if (problem != null)
        {
            frame.Dispose();
            Say(problem, StatusTone.Warning);
            ShowCaptureFeedback(problem, isWarning: true);
            return;
        }
        UpdateLongMeta();
        ShowCaptureFeedback(T("SliceAdded", scroll.Count));
        Say(T("ScrollStatus", scroll.Count, scroll.Size.Width, scroll.Size.Height, ShortcutText(5), ShortcutText(6)), StatusTone.Active);
    }

    private async Task FinishLong()
    {
        if (scroll == null) return;
        if (!scroll.TryCompose(out var composed))
        {
            string message = T("MissingSlices");
            Say(message, StatusTone.Warning);
            ShowCaptureFeedback(message, isWarning: true);
            return;
        }
        using var image = composed!;
        EndLong();
        if (!inBackground) ShowDashboard();
        await SaveImage(image, T("DialogFile"));
        if (inBackground) ShowCaptureFeedback(T("LongSaved"));
    }

    private void EndLong()
    {
        captureFeedback?.Dismiss();
        captureOutline?.Hide();
        scroll?.Dispose();
        scroll = null;
        UpdateDockVisibility();
        UpdateInteractionState();
    }

    private void UpdateLongMeta()
    {
        if (scroll == null) return;
        longMeta.Text = T("ScrollDimensions", scroll.Count, scroll.Size.Width, scroll.Size.Height);
    }

    private void UpdateDockVisibility()
    {
        bool longActive = scroll != null;
        longHeading.Visible = longActive;
        longMeta.Visible = longActive;
        nextButton.Visible = longActive;
        saveLong.Visible = longActive;
        cancelLong.Visible = longActive;

        recentHeading.Visible = !longActive;
        recent.Visible = !longActive;
        openLatest.Visible = !longActive && latest != null;
        copyLatest.Visible = !longActive && latestImage != null;

        if (openLatest.Visible)
        {
            int x = copyLatest.Visible ? Sx(610) : Sx(768);
            openLatest.Location = new Point(x, Sy(540));
        }

        Invalidate(Rectangle.Ceiling(Sr(24, 520, 892, 76)));
    }

    private void UpdateInteractionState()
    {
        bool isRecording = recording != null;
        bool isLong = scroll != null;

        regionShotButton.Enabled = !isRecording && !isLong;
        screenShotButton.Enabled = !isRecording && !isLong;
        videoButton.Enabled = !isLong && !stopping;
        longShotButton.Enabled = !isRecording && !isLong;

        display.Enabled = !isRecording;
        fps.Enabled = !isRecording;
        cursor.Enabled = !isRecording;
        audioButton.Enabled = !isRecording;
    }

    private Task EditWindows()
    {
        using var dialog = new WindowsSettingsDialog(minimizesToTray, (startup, minimize, language) =>
        {
            bool previousMinimize = minimizesToTray;
            WindowsSettings.SetMinimize(minimize);
            try { WindowsSettings.SetStartup(startup); }
            catch
            {
                WindowsSettings.SetMinimize(previousMinimize);
                throw;
            }
            minimizesToTray = minimize;
            if (language != SelectedLanguage) SetLanguage(language);
        });
        if (dialog.ShowDialog(this) == DialogResult.OK)
            Say(T(NeedsRestart ? "RestartForLanguage" : "SettingsSaved"), StatusTone.Success);
        return Task.CompletedTask;
    }

    private async Task CheckUpdates()
    {
        if (recording != null || scroll != null)
        {
            Say(T("StopBeforeUpdate"), StatusTone.Warning);
            return;
        }

        Say(T("CheckingUpdates"), StatusTone.Active);
        var release = await AppUpdates.CheckAsync();
        if (release == null)
        {
            Say(T("UpToDate", AppUpdates.Current.ToString(3)), StatusTone.Idle);
            return;
        }

        using var dialog = new UpdateDialog(release.Version);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            Say(T("UpdateDeferred", release.Version), StatusTone.Idle);
            return;
        }

        Say(T("DownloadingUpdate", release.Version), StatusTone.Active);
        await AppUpdates.StageAndStartAsync(release);
        Close();
    }

    private async Task<string?> GetEncoder()
    {
        var existing = EncoderSetup.Find();
        if (existing != null) return existing;
        ShowDashboard();
        using var dialog = new EncoderSetupDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return null;
        Say(T("DownloadingEncoder"), StatusTone.Active);
        var encoder = await EncoderSetup.DownloadAsync();
        Say(T("EncoderReady"), StatusTone.Success);
        return encoder;
    }

    private async Task EditAudio()
    {
        if (recording != null) return;
        var encoder = await GetEncoder();
        if (encoder == null) return;
        Say(T("FindingAudio"), StatusTone.Active);
        var inputs = await AudioInput.ListAsync(encoder);
        using var dialog = new AudioDialog(inputs, audioInput);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            audioInput = dialog.SelectedInput;
            audioButton.Text = audioInput == null ? T("AudioOff") : T("AudioOn");
            audioButton.AccessibleName = audioInput == null ? T("AudioOffAccessible") : T("AudioOnAccessible", audioInput.Name);
            audioButton.Invalidate();
        }

        Say(audioInput == null ? T("VideoSilent") : T("SelectedAudio", audioInput.Name), StatusTone.Idle);
    }

    private async Task ToggleRecord()
    {
        if (stopping || scroll != null) return;
        if (recording != null)
        {
            stopping = true;
            UpdateInteractionState();
            Say(T("FinalizingVideo"), StatusTone.Recording);
            try
            {
                if (!recording.HasExited)
                {
                    recording.StandardInput.WriteLine("q");
                    recording.StandardInput.Flush();
                }
            }
            catch (IOException) when (recording.HasExited) { }
            return;
        }

        var encoder = await GetEncoder();
        if (encoder == null) return;
        var area = await SelectArea(false);
        if (area == null) return;
        string path = NewPath(T("RecordingFile"), ".mp4");
        string temporary = path + ".part.mp4";
        int[] rates = [15, 30, 60];
        var process = ScreenCapture.Record(encoder, area.Value, rates[fps.SelectedIndex], cursor.Checked, temporary, audioInput);
        var errorTask = process.StandardError.ReadToEndAsync();
        recording = process;
        tray.Icon = recordingIcon;
        elapsed.Restart();
        timer.Start();
        UpdateInteractionState();
        UpdateRecording();

        _ = ObserveRecording(process, errorTask, temporary, path);
        if (recording != null) ShowCaptureOutline(area.Value, video: true);
    }

    private async Task ObserveRecording(Process process, Task<string> errors, string temporary, string path)
    {
        try
        {
            await process.WaitForExitAsync();
            string error = (await errors).Trim();
            if (process.ExitCode != 0 || !File.Exists(temporary) || new FileInfo(temporary).Length == 0)
                throw new InvalidOperationException(string.IsNullOrEmpty(error) ? T("RecordingNotSaved") : error);
            File.Move(temporary, path);
            RefreshRecent();
            Say(T("SavedFile", Path.GetFileName(path)), StatusTone.Success);
        }
        catch (Exception ex)
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            Say(T("RecordingFailed", ex.Message), StatusTone.Error);
        }
        finally
        {
            captureOutline?.Hide();
            timer.Stop();
            elapsed.Reset();
            process.Dispose();
            recording = null;
            stopping = false;
            tray.Icon = appIcon;
            videoButton.SetContent(
                T("StartRecording"),
                T("RecordingSubtitle"),
                ShortcutText(3),
                GlyphKind.Video);
            UpdateInteractionState();
            if (exitAfterRecording) Close();
            else if (!inBackground) ShowDashboard();
        }
    }

    private void UpdateRecording()
    {
        if (stopping) return;
        string time = elapsed.Elapsed.ToString(@"hh\:mm\:ss");
        videoButton.SetContent(
            T("StopRecording"),
            audioInput == null ? T("RecordingSilent") : T("RecordingWithAudio"),
            ShortcutText(3),
            GlyphKind.RecordDot,
            recording: true,
            timer: time);
        Say(T("RecordingStatus", time, ShortcutText(3)), StatusTone.Recording);
    }

    private async Task SaveImage(Bitmap bitmap, string prefix)
    {
        string path = NewPath(prefix, ".png");
        bitmap.Save(path, ImageFormat.Png);
        RefreshRecent();
        if (autoCopy.Checked)
        {
            try
            {
                await CopyImage(bitmap);
                Say(T("SavedAndCopied", Path.GetFileName(path)), StatusTone.Success);
                return;
            }
            catch (ExternalException)
            {
                Say(T("ClipboardBusy"), StatusTone.Warning);
                return;
            }
        }
        Say(T("SavedFile", Path.GetFileName(path)), StatusTone.Success);
    }

    private static async Task CopyImage(Bitmap bitmap)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                using var png = new MemoryStream();
                bitmap.Save(png, ImageFormat.Png);
                png.Position = 0;
                var data = new DataObject();
                data.SetImage(bitmap);
                data.SetData("PNG", false, png);
                Clipboard.SetDataObject(data, true, 4, 75);
                return;
            }
            catch (ExternalException) when (attempt < 2) { await Task.Delay(120); }
        }
    }

    private string NewPath(string prefix, string extension)
    {
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss-fff}{extension}");
    }

    private void RefreshRecent()
    {
        string[] files = Directory.Exists(folder) ? Directory.EnumerateFiles(folder)
            .Where(file => !file.EndsWith(".part.mp4", StringComparison.OrdinalIgnoreCase) &&
                (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                 file.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(File.GetLastWriteTimeUtc).ToArray() : [];
        latest = files.FirstOrDefault();
        latestImage = files.FirstOrDefault(file => file.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

        if (latest == null)
        {
            recent.Text = T("NoRecordings");
            recent.ForeColor = Theme.InkSecondary;
            recent.AccessibleName = T("NoRecentAccessible");
        }
        else
        {
            string name = Path.GetFileName(latest);
            recent.Text = name;
            recent.ForeColor = Theme.Ink;
            recent.AccessibleName = T("RecentAccessible", name);
        }

        UpdateDockVisibility();
    }

    public void StartInBackground()
    {
        inBackground = true;
        _ = Handle; // Global shortcuts need a window handle even when the dashboard stays hidden.
    }

    public void ShowDashboard()
    {
        inBackground = false;
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (minimizesToTray && Visible && WindowState == FormWindowState.Minimized)
        {
            inBackground = true;
            Hide();
            WindowState = FormWindowState.Normal;
        }
    }

    private void Say(string message, StatusTone tone = StatusTone.Idle)
    {
        statusTone = tone;
        status.Text = message;
        status.ForeColor = tone switch
        {
            StatusTone.Recording => Theme.CoralBright,
            StatusTone.Error => Theme.CoralBright,
            StatusTone.Warning => Theme.Amber,
            StatusTone.Success => Theme.Ink,
            StatusTone.Active => Theme.Ink,
            _ => Theme.InkSecondary
        };
        tray.Text = message.Length > 63 ? message[..63] : message;
        Invalidate(Rectangle.Ceiling(Sr(28, 608, 42, 38)));
    }

    private void ShowCaptureOutline(Rectangle area, bool video)
    {
        captureOutline ??= new CaptureOutline();
        captureOutline.ShowArea(area, video);
    }

    private void ShowCaptureFeedback(string message, bool isWarning = false, Rectangle? area = null)
    {
        captureFeedback ??= new CaptureFeedback();
        captureFeedback.ShowMessage(area ?? scrollArea, message, isWarning);
    }

    private static void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    private string ShortcutText(int id) => ShortcutSettings.Describe(shortcuts[id - 1]);

    private Task EditShortcuts()
    {
        if (recording != null || scroll != null)
        {
            Say(T("StopBeforeShortcuts"), StatusTone.Warning);
            return Task.CompletedTask;
        }

        // Release existing shortcuts while the editor captures key presses.
        UnregisterShortcuts();
        bool saved = false;
        try
        {
            using var dialog = new ShortcutDialog(shortcuts, values =>
            {
                var duplicate = values.GroupBy(value => value).FirstOrDefault(group => group.Count() > 1);
                if (duplicate != null) return T("DuplicateShortcut", ShortcutSettings.Describe(duplicate.Key));

                string? failure = RegisterShortcuts(values);
                if (failure != null)
                {
                    UnregisterShortcuts();
                    return failure == ShortcutSettings.Describe(Keys.PrintScreen)
                        ? T("PrintScreenWindowsHint")
                        : T("ShortcutRegistration", failure);
                }

                try { ShortcutSettings.Save(values); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    UnregisterShortcuts();
                    return T("ShortcutsSaveFailed");
                }

                shortcuts = values;
                saved = true;
                return null;
            });
            dialog.ShowDialog(this);
        }
        finally
        {
            shortcutsAvailable = saved || RegisterShortcuts(shortcuts) == null;
            UpdateShortcutLabels();
        }
        if (saved) Say(T("ShortcutsSaved"), StatusTone.Success);
        else if (!shortcutsAvailable) Say(T("ShortcutsBusyHelp"), StatusTone.Warning);
        return Task.CompletedTask;
    }

    private string? RegisterShortcuts(Keys[] values)
    {
        string? failure = null;
        for (int i = 0; i < values.Length; i++)
        {
            Keys value = values[i];
            uint modifiers = 0x4000; // MOD_NOREPEAT
            if ((value & Keys.Alt) != 0) modifiers |= 0x0001;
            if ((value & Keys.Control) != 0) modifiers |= 0x0002;
            if ((value & Keys.Shift) != 0) modifiers |= 0x0004;
            if (!RegisterHotKey(Handle, i + 1, modifiers, (uint)(value & Keys.KeyCode)))
                failure ??= ShortcutSettings.Describe(value);
        }
        return failure;
    }

    private void UnregisterShortcuts()
    {
        for (int id = 1; id <= shortcuts.Length; id++) UnregisterHotKey(Handle, id);
    }

    private void UpdateShortcutLabels()
    {
        ActionCardButton[] cards = [regionShotButton, screenShotButton, videoButton, longShotButton];
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            card.SetContent(card.Title, card.Subtitle, ShortcutText(i + 1), card.Glyph);
        }

        nextButton.ShortcutText = ShortcutText(5);
        nextButton.AccessibleName = T("AddSliceAccessible", ShortcutText(5));
        nextButton.Invalidate();
        saveLong.ShortcutText = ShortcutText(6);
        saveLong.AccessibleName = T("SaveAccessible", ShortcutText(6));
        saveLong.Invalidate();
        foreach (var (id, item) in shortcutMenuItems) item.ShortcutKeyDisplayString = ShortcutText(id);

        shortcutHint.Text = shortcutsAvailable ? T("ShortcutsActive") : T("ShortcutsBusy");
        shortcutHint.ForeColor = shortcutsAvailable ? Theme.InkSubtle : Theme.Amber;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindowChrome(Handle);
        shortcutsAvailable = RegisterShortcuts(shortcuts) == null;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!shortcutsAvailable)
        {
            shortcutHint.Text = T("ShortcutsBusy");
            shortcutHint.ForeColor = Theme.Amber;
            Say(T("ShortcutsBusyHelp"), StatusTone.Warning);
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        UnregisterShortcuts();
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (message.Msg != 0x0312) return;
        switch (message.WParam.ToInt32())
        {
            case 1: _ = Run(() => Screenshot(true)); break;
            case 2: _ = Run(() => Screenshot(false)); break;
            case 3: _ = Run(ToggleRecord); break;
            case 4: _ = Run(StartLong); break;
            case 5: _ = Run(NextLong); break;
            case 6: _ = Run(FinishLong); break;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (recording != null)
        {
            e.Cancel = true;
            exitAfterRecording = true;
            _ = Run(ToggleRecord);
            return;
        }
        EndLong();
        timer.Dispose();
        tray.Dispose();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            captureFeedback?.Dispose();
            captureOutline?.Dispose();
            recordingIcon.Dispose();
            appIcon.Dispose();
            foreach (var font in ownedFonts)
                font.Dispose();
            ownedFonts.Clear();
        }
        base.Dispose(disposing);
    }

    private static Icon CreateAppIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var tile = new RectangleF(1.5f, 1.5f, 29f, 29f);
        using (var bg = new LinearGradientBrush(tile, Color.FromArgb(24, 46, 58), Color.FromArgb(14, 22, 36), 45f))
            g.FillRoundedRectangle(bg, tile, 7f);
        using (var border = new Pen(Theme.MintBorder, 1.4f))
            g.DrawRoundedRectangle(border, tile, 7f);

        Shapes.DrawGlyph(g, GlyphKind.Crop, new RectangleF(8.5f, 8.5f, 15f, 15f), Theme.Mint, 2.2f);

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    private static Icon CreateRecordingIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        using var ring = new SolidBrush(Color.FromArgb(46, 18, 28));
        using var ringBorder = new Pen(Theme.CoralBorder, 1.5f);
        using var red = new SolidBrush(Theme.Coral);
        g.FillEllipse(ring, 2, 2, 28, 28);
        g.DrawEllipse(ringBorder, 2, 2, 28, 28);
        g.FillEllipse(red, 8, 8, 16, 16);

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);

}
