global using static Blik.Localization;

using System.Globalization;
using System.Resources;
using Microsoft.Win32;

namespace Blik;

internal static class Localization
{
    private const string SettingsKey = @"HKEY_CURRENT_USER\Software\Oybes\Blik";
    private const string LanguageValue = "Language";
    private static readonly ResourceManager Strings = new("Blik.Strings", typeof(Localization).Assembly);
    private static readonly string WindowsLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    private static readonly CultureInfo LanguageCulture = CultureInfo.GetCultureInfo(ResolveLanguage(SelectedLanguage));

    public static string SelectedLanguage
    {
        get
        {
            try
            {
                string? value = Registry.GetValue(SettingsKey, LanguageValue, null) as string;
                return value is "da" or "en" ? value : "";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                return "";
            }
        }
    }

    public static bool NeedsRestart => LanguageCulture.Name != ResolveLanguage(SelectedLanguage);

    public static void SetLanguage(string choice) =>
        Registry.SetValue(SettingsKey, LanguageValue, choice, RegistryValueKind.String);

    private static string ResolveLanguage(string choice) =>
        (choice.Length == 0 ? WindowsLanguage : choice) == "da" ? "da" : "en";

    public static string T(string key, params object?[] values)
    {
        string format = Strings.GetString(key, LanguageCulture) ?? throw new MissingManifestResourceException(key);
        return values.Length == 0 ? format : string.Format(LanguageCulture, format, values);
    }
}
