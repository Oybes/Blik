using System.Text.Json;

namespace Blik;

internal static class ShortcutSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Blik", "shortcuts.json");

    public static readonly string[] Actions =
    [
        "Screenshot af område", "Screenshot af skærm", "Start / stop skærmoptagelse",
        "Start langt screenshot", "Tilføj udsnit", "Gem langt screenshot"
    ];

    public static Keys[] Defaults() => Enumerable.Range(0, Actions.Length)
        .Select(index => Keys.Control | Keys.Shift | (Keys)((int)Keys.F1 + index)).ToArray();

    public static Keys[] Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var values = JsonSerializer.Deserialize<Keys[]>(File.ReadAllText(FilePath));
                if (values?.Length == Actions.Length && values.All(IsSupported) &&
                    values.Distinct().Count() == Actions.Length) return values;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return Defaults();
    }

    public static void Save(Keys[] values)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(values));
            File.Move(temporary, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public static bool IsSupported(Keys chord)
    {
        var key = chord & Keys.KeyCode;
        return (chord & (Keys.Control | Keys.Alt)) != 0 &&
            (key is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or
                >= Keys.F1 and <= Keys.F24 or Keys.Space or Keys.Insert or
                Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or
                Keys.Left or Keys.Right or Keys.Up or Keys.Down) && key != Keys.F12;
    }

    public static string Describe(Keys chord)
    {
        var key = chord & Keys.KeyCode;
        string name = key switch
        {
            >= Keys.D0 and <= Keys.D9 => ((int)key - (int)Keys.D0).ToString(),
            Keys.Space => "Mellemrum", Keys.Left => "←", Keys.Right => "→",
            Keys.Up => "↑", Keys.Down => "↓", _ => key.ToString()
        };
        return ((chord & Keys.Control) != 0 ? "Ctrl+" : "") +
            ((chord & Keys.Alt) != 0 ? "Alt+" : "") +
            ((chord & Keys.Shift) != 0 ? "Shift+" : "") + name;
    }
}

internal sealed class ShortcutDialog : BlikDialog
{
    public ShortcutDialog(Keys[] current, Func<Keys[], string?> apply)
        : base("Genveje", "Vælg et felt, og tryk din nye genvej med Ctrl eller Alt.", new Size(600, 440))
    {
        var notice = AddLabel("", new Rectangle(24, 348, 552, 36));
        notice.ForeColor = Theme.Amber;
        var fields = current.Select((value, index) =>
        {
            int y = 91 + index * 41;
            AddLabel(ShortcutSettings.Actions[index], new Rectangle(24, y, 279, 34));
            var field = new ShortcutField(value, message => notice.Text = message)
            {
                Bounds = new Rectangle(315, y, 261, 34), AccessibleName = ShortcutSettings.Actions[index]
            };
            Controls.Add(field);
            return field;
        }).ToArray();

        var reset = AddButton("Gendan standarder", new Rectangle(24, 386, 205, 36), BlikButtonVariant.Ghost);
        reset.Click += (_, _) =>
        {
            var defaults = ShortcutSettings.Defaults();
            for (int i = 0; i < fields.Length; i++) fields[i].SetChord(defaults[i]);
            notice.Text = "";
        };

        CancelButton = AddButton("Annuller", new Rectangle(277, 386, 130, 36), result: DialogResult.Cancel);
        var save = AddButton("Gem genveje", new Rectangle(419, 386, 157, 36), BlikButtonVariant.Primary);
        AcceptButton = save;
        save.Click += (_, _) =>
        {
            string? error = apply(fields.Select(field => field.Chord).ToArray());
            if (error == null) DialogResult = DialogResult.OK;
            else notice.Text = error;
        };
    }

    private sealed class ShortcutField : BlikButton
    {
        private readonly Action<string> feedback;
        public Keys Chord { get; private set; }

        public ShortcutField(Keys chord, Action<string> feedback)
            : base(ShortcutSettings.Describe(chord))
        {
            this.feedback = feedback;
            AccessibleRole = AccessibleRole.PushButton;
            SetChord(chord);
        }

        public void SetChord(Keys chord)
        {
            Chord = chord;
            Text = ShortcutSettings.Describe(chord);
            AccessibleDescription = $"Aktuel genvej: {Text}. Tryk en tast kombineret med Ctrl eller Alt.";
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ShortcutSettings.IsSupported(keyData))
            {
                SetChord(keyData);
                feedback("");
                return true;
            }
            if ((keyData & (Keys.Control | Keys.Alt)) != 0 && (keyData & Keys.KeyCode) != Keys.Tab)
            {
                feedback("Vælg Ctrl eller Alt sammen med fx et bogstav, tal eller en F-tast.");
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
