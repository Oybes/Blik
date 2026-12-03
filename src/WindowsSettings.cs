using Microsoft.Win32;

namespace Blik;

internal static class WindowsSettings
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string SettingsKey = @"Software\Oybes\Blik";
    private const string StartupValue = "Oybes.Blik";
    private const string MinimizeValue = "MinimizeToTray";

    public static bool StartsWithWindows =>
        Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, StartupValue, null) is string;

    public static bool MinimizesToTray =>
        Registry.GetValue(@"HKEY_CURRENT_USER\" + SettingsKey, MinimizeValue, 0) is 1;

    public static void SetStartup(bool enabled)
    {
        if (!enabled)
        {
            using var existing = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            existing?.DeleteValue(StartupValue, throwOnMissingValue: false);
            return;
        }

        string process = Environment.ProcessPath ?? "";
        if (!Path.GetFileName(process).Equals("Blik.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(T("StartupExeRequired"));
        string command = $"\"{process}\" --background";
        if (command.Length > 260)
            throw new InvalidOperationException(T("ShorterExePath"));

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(StartupValue, command, RegistryValueKind.String);
    }

    public static void SetMinimize(bool enabled) =>
        Registry.SetValue(@"HKEY_CURRENT_USER\" + SettingsKey, MinimizeValue, enabled ? 1 : 0, RegistryValueKind.DWord);
}

internal sealed class WindowsSettingsDialog : BlikDialog
{
    public WindowsSettingsDialog(bool minimizesToTray, Action<bool, bool, string> save)
        : base(T("AppSettings"), T("AppSettingsInfo"), new Size(520, 346))
    {
        var startup = new DarkToggleCheckBox(T("LaunchAtLogin"), WindowsSettings.StartsWithWindows)
        {
            Bounds = new Rectangle(24, 86, 472, 40)
        };
        var minimize = new DarkToggleCheckBox(T("MinimizeToTray"), minimizesToTray)
        {
            Bounds = new Rectangle(24, 127, 472, 40)
        };
        Controls.AddRange([startup, minimize]);
        AddLabel(T("Language"), new Rectangle(24, 173, 472, 24));
        var languages = new DarkComboBox
        {
            Bounds = new Rectangle(24, 200, 472, 35), DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = T("Language")
        };
        languages.Items.AddRange([T("SystemLanguage"), "Dansk", "English"]);
        string[] languageCodes = ["", "da", "en"];
        languages.SelectedIndex = Array.IndexOf(languageCodes, SelectedLanguage);
        Controls.Add(languages);
        var notice = AddLabel("", new Rectangle(24, 240, 472, 45));
        notice.ForeColor = Theme.Amber;
        CancelButton = AddButton(T("Cancel"), new Rectangle(220, 292, 130, 36), result: DialogResult.Cancel);
        var apply = AddButton(T("Save"), new Rectangle(362, 292, 134, 36), BlikButtonVariant.Primary);
        AcceptButton = apply;
        apply.Click += (_, _) =>
        {
            try
            {
                save(startup.Checked, minimize.Checked, languageCodes[languages.SelectedIndex]);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                System.Security.SecurityException or InvalidOperationException)
            {
                notice.Text = ex.Message;
            }
        };
    }
}
