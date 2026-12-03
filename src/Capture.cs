using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Blik;

internal static class ScreenCapture
{
    public static Bitmap ScreenImage(Rectangle area)
    {
        var bitmap = new Bitmap(area.Width, area.Height, PixelFormat.Format24bppRgb);
        try
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(area.Location, Point.Empty, area.Size, CopyPixelOperation.SourceCopy);
            return bitmap;
        }
        catch { bitmap.Dispose(); throw; }
    }

    public static Process Record(string encoder, Rectangle area, int fps, bool cursor, string path, AudioInput? audio = null)
    {
        var start = new ProcessStartInfo(encoder)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardError = true
        };
        var origin = Screen.PrimaryScreen!.Bounds.Location;
        foreach (var arg in new[]
        {
            "-hide_banner", "-loglevel", "error", "-thread_queue_size", "8", "-f", "gdigrab", "-framerate", fps.ToString(),
            "-draw_mouse", cursor ? "1" : "0", "-offset_x", (area.X - origin.X).ToString(),
            "-offset_y", (area.Y - origin.Y).ToString(), "-video_size", $"{area.Width}x{area.Height}",
            "-i", "desktop"
        }) start.ArgumentList.Add(arg);

        if (audio != null)
        {
            foreach (var arg in new[]
            {
                "-thread_queue_size", "256", "-use_wallclock_as_timestamps", "1",
                "-isync", "0", "-f", "dshow", "-i", $"audio={audio.Identifier}",
                "-map", "0:v:0", "-map", "1:a:0", "-c:a", "aac", "-b:a", "160k",
                "-af", "aresample=async=1"
            }) start.ArgumentList.Add(arg);
        }
        else start.ArgumentList.Add("-an");

        foreach (var arg in new[]
        {
            "-vf", "pad=ceil(iw/2)*2:ceil(ih/2)*2", "-c:v", "libx264", "-preset", "ultrafast", "-crf", "20", "-pix_fmt", "yuv420p",
            "-movflags", "+faststart", "-n", path
        }) start.ArgumentList.Add(arg);
        return Process.Start(start) ?? throw new InvalidOperationException("FFmpeg kunne ikke startes.");
    }
}

internal sealed class RegionPicker : Form
{
    private readonly Bitmap desktop;
    private readonly Font hudFont = Theme.CreateFont(9.5f, FontStyle.Bold);
    private readonly Font dimFont = Theme.CreateMonoFont(9f, FontStyle.Bold);
    private Point start;
    private bool dragging;
    private Rectangle selection;
    public Rectangle Area { get; private set; }

    public RegionPicker()
    {
        var bounds = SystemInformation.VirtualScreen;
        desktop = ScreenCapture.ScreenImage(bounds);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        KeyPreview = true;
        ShowInTaskbar = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(desktop, 0, 0);
        using var shade = new SolidBrush(Color.FromArgb(148, 8, 13, 24));
        g.FillRectangle(shade, ClientRectangle);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var monitor = Screen.FromPoint(Cursor.Position).Bounds;
        var monitorClient = RectangleToClient(monitor);

        if (!selection.IsEmpty)
        {
            g.DrawImage(desktop, selection, selection, GraphicsUnit.Pixel);
            using var halo = new Pen(Color.FromArgb(150, 8, 13, 24), 4f);
            g.DrawRectangle(halo, selection);
            using var outline = new Pen(Theme.Mint, 2f);
            g.DrawRectangle(outline, selection);

            int arm = Math.Min(12, Math.Min(selection.Width, selection.Height) / 3);
            if (arm >= 4)
            {
                using var corner = new Pen(Theme.MintHover, 3f);
                g.DrawLines(corner, (Point[])[new Point(selection.Left, selection.Top + arm), new Point(selection.Left, selection.Top), new Point(selection.Left + arm, selection.Top)]);
                g.DrawLines(corner, (Point[])[new Point(selection.Right - arm, selection.Top), new Point(selection.Right, selection.Top), new Point(selection.Right, selection.Top + arm)]);
                g.DrawLines(corner, (Point[])[new Point(selection.Right, selection.Bottom - arm), new Point(selection.Right, selection.Bottom), new Point(selection.Right - arm, selection.Bottom)]);
                g.DrawLines(corner, (Point[])[new Point(selection.Left + arm, selection.Bottom), new Point(selection.Left, selection.Bottom), new Point(selection.Left, selection.Bottom - arm)]);
            }

            string dims = $"{selection.Width} × {selection.Height} px";
            var dimSize = TextRenderer.MeasureText(g, dims, dimFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            int pillW = dimSize.Width + 20;
            int pillH = 28;
            int pillX = Math.Clamp(selection.Left, monitorClient.Left + 12, Math.Max(monitorClient.Left + 12, monitorClient.Right - pillW - 12));
            int pillY = selection.Top - pillH - 10;
            if (pillY < monitorClient.Top + 12)
                pillY = selection.Bottom + 10;
            if (pillY + pillH > monitorClient.Bottom - 12)
                pillY = selection.Top + 10;

            var dimRect = new Rectangle(pillX, pillY, pillW, pillH);
            using var dimBg = new SolidBrush(Color.FromArgb(236, Theme.Surface));
            using var dimBorder = new Pen(Theme.MintBorder, 1f);
            g.FillRoundedRectangle(dimBg, dimRect, 8);
            g.DrawRoundedRectangle(dimBorder, dimRect, 8);
            TextRenderer.DrawText(g, dims, dimFont, dimRect, Theme.Mint,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        const string hudText = "Træk for at vælge område   ·   Esc annullerer";
        var hudSize = TextRenderer.MeasureText(g, hudText, hudFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        int hudW = hudSize.Width + 44;
        int hudH = 42;
        var hudRect = new Rectangle(
            monitorClient.Left + (monitorClient.Width - hudW) / 2,
            monitorClient.Top + 22,
            hudW,
            hudH);

        if (selection.IsEmpty || !selection.IntersectsWith(hudRect))
        {
            using var box = new SolidBrush(Color.FromArgb(238, Theme.Surface));
            using var boxBorder = new Pen(Theme.BorderStrong, 1f);
            using var dot = new SolidBrush(Theme.Mint);
            g.FillRoundedRectangle(box, hudRect, 11);
            g.DrawRoundedRectangle(boxBorder, hudRect, 11);
            g.FillEllipse(dot, hudRect.Left + 16, hudRect.Top + (hudH - 8) / 2, 8, 8);
            TextRenderer.DrawText(g, hudText, hudFont,
                new Rectangle(hudRect.Left + 32, hudRect.Top, hudRect.Width - 40, hudRect.Height),
                Theme.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        start = e.Location;
        dragging = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!dragging) return;
        selection = Rectangle.Intersect(ClientRectangle, Rectangle.FromLTRB(
            Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y)));
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging || e.Button != MouseButtons.Left) return;
        OnMouseMove(e);
        dragging = false;
        Capture = false;
        if (selection.Width < 16 || selection.Height < 16) return;
        Area = RectangleToScreen(selection);
        DialogResult = DialogResult.OK;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
        DialogResult = DialogResult.Cancel;
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            desktop.Dispose();
            hudFont.Dispose();
            dimFont.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal sealed class ScrollCapture : IDisposable
{
    private readonly Dictionary<Point, Bitmap> tiles = [];
    private readonly Size viewport;
    private Point current;
    private Rectangle bounds;
    public Size Size => bounds.Size;
    public int Count => tiles.Count;

    public ScrollCapture(Bitmap first)
    {
        viewport = first.Size;
        bounds = new Rectangle(Point.Empty, viewport);
        tiles.Add(Point.Empty, first);
    }

    public string? Append(Bitmap frame)
    {
        var previous = tiles[current];
        var vertical = MatchAxis(previous, frame, horizontal: false);
        var horizontal = MatchAxis(previous, frame, horizontal: true);
        if (vertical.Shift == 0 && horizontal.Shift == 0 && Math.Min(vertical.Score, horizontal.Score) == 0)
            return "Udsnittet er uændret. Rul til siden eller op eller ned, og prøv igen.";
        if (vertical.Shift == 0) vertical.Score = double.PositiveInfinity;
        if (horizontal.Shift == 0) horizontal.Score = double.PositiveInfinity;
        if (Math.Min(vertical.Score, horizontal.Score) == double.PositiveInfinity ||
            Math.Abs(vertical.Score - horizontal.Score) < 0.045)
            return "Intet sikkert overlap. Rul kun i én retning ad gangen, og behold noget af det forrige udsnit.";

        var movement = vertical.Score < horizontal.Score ? new Point(0, vertical.Shift) : new Point(horizontal.Shift, 0);
        var position = new Point(current.X + movement.X, current.Y + movement.Y);
        var expanded = Rectangle.Union(bounds, new Rectangle(position, viewport));
        if (expanded.Width > 24000 || expanded.Height > 24000 ||
            (long)expanded.Width * expanded.Height > 40_000_000 ||
            (!tiles.ContainsKey(position) && (long)(tiles.Count + 1) * viewport.Width * viewport.Height > 80_000_000))
            return "Billedet har nået størrelsesgrænsen.";

        if (tiles.Remove(position, out var old)) old.Dispose();
        tiles.Add(position, frame);
        current = position;
        bounds = expanded;
        return null;
    }

    public bool TryCompose(out Bitmap? result)
    {
        var regions = tiles.Keys.Select(point => new Rectangle(point, viewport)).ToArray();
        using var missing = new Region(bounds);
        foreach (var region in regions) missing.Exclude(region);
        using var matrix = new Matrix();
        if (missing.GetRegionScans(matrix).Length != 0)
        {
            result = null;
            return false;
        }

        result = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        using var graphics = Graphics.FromImage(result);
        graphics.TranslateTransform(-bounds.X, -bounds.Y);
        foreach (var (position, tile) in tiles) graphics.DrawImageUnscaled(tile, position);

        // Aligned neighbours meet halfway through their overlap, away from fixed viewport edges.
        foreach (var (position, tile) in tiles)
        {
            int left = 0, right = viewport.Width, top = 0, bottom = viewport.Height;
            foreach (var other in tiles.Keys)
            {
                int dx = other.X - position.X, dy = other.Y - position.Y;
                if (dy == 0 && dx < 0 && dx > -viewport.Width) left = Math.Max(left, (viewport.Width + dx) / 2);
                if (dy == 0 && dx > 0 && dx < viewport.Width) right = Math.Min(right, (viewport.Width + dx) / 2);
                if (dx == 0 && dy < 0 && dy > -viewport.Height) top = Math.Max(top, (viewport.Height + dy) / 2);
                if (dx == 0 && dy > 0 && dy < viewport.Height) bottom = Math.Min(bottom, (viewport.Height + dy) / 2);
            }
            var part = Rectangle.FromLTRB(left, top, right, bottom);
            graphics.DrawImage(tile, new Rectangle(position.X + left, position.Y + top, part.Width, part.Height),
                part, GraphicsUnit.Pixel);
        }
        return true;
    }

    private static (int Shift, double Score) MatchAxis(Bitmap before, Bitmap after, bool horizontal)
    {
        using var rotatedBefore = horizontal ? (Bitmap)before.Clone() : null;
        using var rotatedAfter = horizontal ? (Bitmap)after.Clone() : null;
        rotatedBefore?.RotateFlip(RotateFlipType.Rotate90FlipNone);
        rotatedAfter?.RotateFlip(RotateFlipType.Rotate90FlipNone);
        before = rotatedBefore ?? before;
        after = rotatedAfter ?? after;

        int width = Math.Min(112, Math.Max(12, before.Width / 4));
        int height = before.Height;
        if (height < 72) return (0, double.PositiveInfinity);

        var first = Sample(before, width);
        var next = Sample(after, width);
        const int blockWidth = 8;
        // Leave out the rightmost block when possible, where scrollbars tend to sit.
        int blocks = Math.Max(1, width / blockWidth - 1);
        var stationary = new int[height * blocks];
        int totalChange = 0;
        int firstChangedRow = height, lastChangedRow = -1;
        for (int y = 0; y < height; y++)
        for (int block = 0; block < blocks; block++)
        {
            int offset = y * width + block * blockWidth;
            int difference = 0;
            for (int x = 0; x < blockWidth; x++)
                difference += Math.Abs(first[offset + x] - next[offset + x]);
            stationary[y * blocks + block] = difference;
            totalChange += difference;
            if (difference >= 10)
            {
                firstChangedRow = Math.Min(firstChangedRow, y);
                lastChangedRow = y;
            }
        }

        if (totalChange < height * blocks * 0.3) return (0, 0);

        double Score(int shift, int rowStep)
        {
            long error = 0;
            long signal = 0;
            int matchingBlocks = 0;
            for (int y = Math.Max(firstChangedRow, firstChangedRow - shift);
                 y <= Math.Min(lastChangedRow, lastChangedRow - shift); y += rowStep)
            for (int block = 0; block < blocks; block++)
            {
                int change = stationary[y * blocks + block];
                if (change < 10) continue; // Blank or stationary screen elements carry no scroll signal.

                int offset = y * width + block * blockWidth;
                int shiftedOffset = offset + shift * width;
                int difference = 0;
                for (int x = 0; x < blockWidth; x++)
                    difference += Math.Abs(first[shiftedOffset + x] - next[offset + x]);

                error += Math.Min(difference, change);
                signal += change;
                if (difference * 3 < change) matchingBlocks++;
            }

            return signal < 150 || matchingBlocks < 5 ? double.PositiveInfinity : (double)error / signal + 0.17 * Math.Abs(shift) / height;
        }

        int maximumShift = height - Math.Max(32, height / 5);
        var candidates = Enumerable.Range(-maximumShift, 2 * maximumShift + 1)
            .Where(shift => shift != 0)
            .Select(shift => (Shift: shift, Error: Score(shift, 3)))
            .OrderBy(item => item.Error).Take(24)
            .Select(item => (item.Shift, Error: Score(item.Shift, 1)))
            .OrderBy(item => item.Error).ToList();

        var best = candidates[0];
        if (best.Error > 0.70) return (0, double.PositiveInfinity);
        if (candidates.Any(item => Math.Abs(item.Shift - best.Shift) > 2 &&
                                   item.Error <= best.Error + 0.035)) return (0, double.PositiveInfinity);
        return (best.Shift, best.Error);
    }

    private static byte[] Sample(Bitmap image, int width)
    {
        using var scaled = new Bitmap(width, image.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(image, 0, 0, width, image.Height);
        }
        var data = scaled.LockBits(new Rectangle(0, 0, width, image.Height),
            ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            var bytes = new byte[data.Stride * image.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            var result = new byte[width * image.Height];
            for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * data.Stride + x * 3;
                result[y * width + x] = (byte)((bytes[i] + 2 * bytes[i + 1] + bytes[i + 2]) / 4);
            }
            return result;
        }
        finally { scaled.UnlockBits(data); }
    }

    public void Dispose()
    {
        foreach (var tile in tiles.Values) tile.Dispose();
    }
}
