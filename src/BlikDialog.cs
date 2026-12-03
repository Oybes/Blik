namespace Blik;

internal class BlikDialog : Form
{
    private readonly Font bodyFont = Theme.CreateFont(9.5f);
    private readonly Font titleFont = Theme.CreateFont(14f, FontStyle.Bold);

    protected BlikDialog(string title, string description, Size size)
    {
        Text = $"Blik · {title}";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = size;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Theme.Canvas;
        ForeColor = Theme.Ink;
        Font = bodyFont;

        AddLabel(title, new Rectangle(24, 16, size.Width - 48, 34), titleFont);
        AddLabel(description, new Rectangle(24, 51, size.Width - 48, 29)).ForeColor = Theme.InkSecondary;
    }

    protected Label AddLabel(string text, Rectangle bounds, Font? font = null)
    {
        var label = new Label
        {
            Text = text, Bounds = bounds, Font = font ?? Font, UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(label);
        return label;
    }

    protected BlikButton AddButton(string text, Rectangle bounds,
        BlikButtonVariant variant = BlikButtonVariant.Secondary, DialogResult result = DialogResult.None)
    {
        var button = new BlikButton(text, variant) { Bounds = bounds, DialogResult = result };
        Controls.Add(button);
        return button;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindowChrome(Handle);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            bodyFont.Dispose();
            titleFont.Dispose();
        }
    }
}

internal sealed class AudioDialog : BlikDialog
{
    private readonly DarkComboBox choice;
    public AudioInput? SelectedInput => choice.SelectedItem as AudioInput;

    public AudioDialog(IReadOnlyList<AudioInput> inputs, AudioInput? current)
        : base("Lyd til video", inputs.Count == 0 ? "Windows fandt ingen optageenheder." :
            "Vælg en lydenhed til videooptagelse.", new Size(520, 200))
    {
        choice = new DarkComboBox
        {
            Bounds = new Rectangle(24, 92, 472, 38), DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "Lydenhed"
        };
        choice.Items.Add("Uden lyd");
        foreach (var input in inputs) choice.Items.Add(input);
        choice.SelectedIndex = inputs.ToList().FindIndex(input => input.Identifier == current?.Identifier) + 1;
        Controls.Add(choice);

        CancelButton = AddButton("Annuller", new Rectangle(225, 148, 130, 36), result: DialogResult.Cancel);
        AcceptButton = AddButton("Vælg", new Rectangle(367, 148, 129, 36),
            BlikButtonVariant.Primary, DialogResult.OK);
    }
}
