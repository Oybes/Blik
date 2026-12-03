using System.Drawing.Drawing2D;

namespace Blik;

internal sealed class CaptureFeedback : Form
{
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly Font messageFont = Theme.CreateFont(10f, FontStyle.Bold);
    private string message = "";
    private bool warning;

    public CaptureFeedback()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Theme.InputBg;
        Opacity = 0.97;
        timer.Tick += (_, _) => Dismiss();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            const int noActivate = 0x08000000;
            const int transparent = 0x00000020;
            parameters.ExStyle |= noActivate | transparent;
            return parameters;
        }
    }

    public void ShowMessage(Rectangle captureArea, string text, bool isWarning = false)
    {
        Dismiss();
        message = text;
        warning = isWarning;

        var work = Screen.FromRectangle(captureArea).WorkingArea;
        Location = work.Location;
        _ = Handle;
        float scale = DeviceDpi / 96f;
        int margin = (int)(16 * scale);
        int width = Math.Min((int)((warning ? 390 : 300) * scale), work.Width - 2 * margin);
        int height = (int)((warning ? 82 : 48) * scale);
        var bottomRight = new Rectangle(work.Right - margin - width, work.Bottom - margin - height, width, height);
        var bottomLeft = new Rectangle(work.Left + margin, bottomRight.Y, width, height);
        var topRight = new Rectangle(bottomRight.X, work.Top + margin, width, height);
        var topLeft = new Rectangle(bottomLeft.X, topRight.Y, width, height);
        Rectangle[] corners = [bottomRight, bottomLeft, topRight, topLeft];
        Bounds = corners.MinBy(corner =>
        {
            var overlap = Rectangle.Intersect(corner, captureArea);
            return (long)overlap.Width * overlap.Height;
        });

        Show();
        Invalidate();
        timer.Interval = warning ? 3400 : 1600;
        timer.Start();
    }

    public void Dismiss()
    {
        timer.Stop();
        Hide();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var accent = warning ? Theme.Amber : Theme.Mint;
        float scale = DeviceDpi / 96f;
        using var accentBrush = new SolidBrush(accent);
        using var border = new Pen(Theme.BorderStrong);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        int dot = (int)(8 * scale);
        e.Graphics.FillEllipse(accentBrush, 14 * scale, (Height - dot) / 2f, dot, dot);
        int textLeft = (int)(32 * scale);
        TextRenderer.DrawText(e.Graphics, message, messageFont,
            new Rectangle(textLeft, 0, Width - textLeft - (int)(12 * scale), Height), Theme.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            messageFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
