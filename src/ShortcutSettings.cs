using System.Diagnostics;
using System.Text.Json;

namespace Blik;

internal static class ShortcutSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Blik", "shortcuts.json");

    public static readonly string[] Actions =
    [
        T("RegionScreenshot"), T("ScreenScreenshot"), T("ToggleRecordingShortcut"),
        T("StartLongShortcut"), T("AddSlice"), T("SaveLong")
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
        if (chord == Keys.PrintScreen) return true;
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
            Keys.PrintScreen => "Print Screen",
            Keys.Space => T("SpaceKey"), Keys.Left => "←", Keys.Right => "→",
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
        : base(T("Shortcuts"), T("ShortcutPrompt"), new Size(600, 504))
    {
        var notice = AddLabel("", new Rectangle(24, 380, 552, 64));
        notice.ForeColor = Theme.Amber;
        var fields = new ShortcutField[current.Length];
        var printScreen = AddButton(T("PrintScreenForArea"), new Rectangle(24, 341, 320, 34));
        var keyboard = AddButton(T("OpenKeyboardSettings"), new Rectangle(356, 341, 220, 34));
        var keep = AddButton(T("KeepShortcuts"), new Rectangle(24, 341, 208, 34));
        var take = AddButton(T("TakeShortcut"), new Rectangle(368, 341, 208, 34),
            BlikButtonVariant.Primary);
        (int Requested, int Existing)? conflict = null;

        void ClearConflict(string message = "")
        {
            conflict = null;
            take.Visible = false;
            keep.Visible = false;
            printScreen.Visible = true;
            keyboard.Visible = fields.Any(field => field.Chord == Keys.PrintScreen);
            notice.Text = message;
        }

        void RequestShortcut(int index, Keys chord)
        {
            int existing = Array.FindIndex(fields, field => field.Chord == chord);
            if (existing >= 0 && existing != index)
            {
                conflict = (index, existing);
                printScreen.Visible = false;
                keyboard.Visible = false;
                take.Visible = true;
                keep.Visible = true;
                notice.Text = T("ShortcutTakenBy", ShortcutSettings.Describe(chord),
                    ShortcutSettings.Actions[existing]);
                return;
            }

            fields[index].SetChord(chord);
            ClearConflict(chord == Keys.PrintScreen ? T("PrintScreenWindowsHint") : "");
        }

        for (int i = 0; i < fields.Length; i++)
        {
            int index = i;
            int y = 91 + index * 41;
            AddLabel(ShortcutSettings.Actions[index], new Rectangle(24, y, 279, 34));
            var field = new ShortcutField(current[index], chord => RequestShortcut(index, chord),
                message => notice.Text = message)
            {
                Bounds = new Rectangle(315, y, 261, 34), TabIndex = index,
                AccessibleName = ShortcutSettings.Actions[index]
            };
            fields[index] = field;
            Controls.Add(field);
        }

        printScreen.TabIndex = keep.TabIndex = fields.Length;
        take.TabIndex = keyboard.TabIndex = fields.Length + 1;
        keyboard.Click += (_, _) =>
        {
            try
            {
                using var settings = Process.Start(new ProcessStartInfo("ms-settings:easeofaccess-keyboard")
                    { UseShellExecute = true });
                notice.Text = T("PrintScreenWindowsHint");
            }
            catch (System.ComponentModel.Win32Exception)
            {
                notice.Text = T("OpenKeyboardSettingsFailed");
            }
        };
        printScreen.Click += (_, _) => RequestShortcut(0, Keys.PrintScreen);
        keep.Click += (_, _) => ClearConflict();
        take.Click += (_, _) =>
        {
            if (conflict is not { } pair) return;
            var requested = fields[pair.Requested];
            var existing = fields[pair.Existing];
            var previous = requested.Chord;
            requested.SetChord(existing.Chord);
            existing.SetChord(previous);
            ClearConflict(T("ShortcutsSwapped"));
            requested.Focus();
        };
        ClearConflict(fields.Any(field => field.Chord == Keys.PrintScreen) ? T("PrintScreenWindowsHint") : "");

        var reset = AddButton(T("ResetDefaults"), new Rectangle(24, 450, 205, 36), BlikButtonVariant.Ghost);
        reset.Click += (_, _) =>
        {
            var defaults = ShortcutSettings.Defaults();
            for (int i = 0; i < fields.Length; i++) fields[i].SetChord(defaults[i]);
            ClearConflict();
        };

        CancelButton = AddButton(T("Cancel"), new Rectangle(277, 450, 130, 36), result: DialogResult.Cancel);
        var save = AddButton(T("SaveShortcuts"), new Rectangle(419, 450, 157, 36), BlikButtonVariant.Primary);
        AcceptButton = save;
        save.Click += (_, _) =>
        {
            if (conflict != null)
            {
                take.Focus();
                return;
            }
            string? error = apply(fields.Select(field => field.Chord).ToArray());
            if (error == null) DialogResult = DialogResult.OK;
            else notice.Text = error;
        };
    }

    private sealed class ShortcutField : BlikButton
    {
        private readonly Action<string> feedback;
        private readonly Action<Keys> request;
        public Keys Chord { get; private set; }

        public ShortcutField(Keys chord, Action<Keys> request, Action<string> feedback)
            : base(ShortcutSettings.Describe(chord))
        {
            this.feedback = feedback;
            this.request = request;
            AccessibleRole = AccessibleRole.PushButton;
            SetChord(chord);
        }

        public void SetChord(Keys chord)
        {
            Chord = chord;
            Text = ShortcutSettings.Describe(chord);
            AccessibleDescription = T("CurrentShortcut", Text);
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ShortcutSettings.IsSupported(keyData))
            {
                request(keyData);
                return true;
            }
            if ((keyData & (Keys.Control | Keys.Alt)) != 0 && (keyData & Keys.KeyCode) != Keys.Tab)
            {
                feedback(T("ShortcutHelp"));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
