namespace Blik;

internal sealed class CaptureOutline : Form
{
    private Region? outlineRegion;

    public CaptureOutline()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = true;
        Opacity = 0.99; // A layered, transparent window lets mouse input pass through.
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

    internal static Rectangle[] GetStrips(Rectangle area, IEnumerable<Rectangle> screens, bool inside)
    {
        const int border = 4;
        Rectangle outer = inside ? area : Rectangle.Inflate(area, border, border);
        Rectangle inner = inside ? Rectangle.Inflate(area, -border, -border) : area;
        Rectangle[] edges =
        [
            Rectangle.FromLTRB(outer.Left, outer.Top, outer.Right, inner.Top),
            Rectangle.FromLTRB(outer.Left, inner.Bottom, outer.Right, outer.Bottom),
            Rectangle.FromLTRB(outer.Left, inner.Top, inner.Left, inner.Bottom),
            Rectangle.FromLTRB(inner.Right, inner.Top, outer.Right, inner.Bottom)
        ];
        return screens.SelectMany(screen => edges.Select(edge => Rectangle.Intersect(edge, screen)))
            .Where(piece => piece.Width > 0 && piece.Height > 0).ToArray();
    }

    public void ShowArea(Rectangle area, bool video)
    {
        var screens = Screen.AllScreens.Select(screen => screen.Bounds).ToArray();
        var strips = GetStrips(area, screens, inside: false);
        if (!video && strips.Length < 4)
            strips = GetStrips(area, screens, inside: true);
        if (strips.Length == 0)
        {
            Hide();
            return;
        }

        var bounds = strips.Aggregate(Rectangle.Union);
        var region = new Region();
        region.MakeEmpty();
        foreach (var strip in strips)
            region.Union(new Rectangle(strip.X - bounds.X, strip.Y - bounds.Y, strip.Width, strip.Height));

        BackColor = video ? Theme.CoralBright : Theme.Mint;
        Bounds = bounds;
        Region = region;
        outlineRegion?.Dispose();
        outlineRegion = region;
        Show();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) outlineRegion?.Dispose();
    }
}
