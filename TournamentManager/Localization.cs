using System.Globalization;
using System.Threading;
using System.Windows;
using MahApps.Metro.Controls.Dialogs;
using TournamentManager.Enums;

namespace TournamentManager;

internal static class Localization
{
    private static string systemLanguage = "en";
    private static string activeLanguage = string.Empty;
    private static ResourceDictionary? stringsDictionary;

    public static event EventHandler? LanguageChanged;

    public static string Get(string key) => (string)Application.Current.FindResource(key);

    public static string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);

    public static string GetRole(Permission role) => Get($"Role_{role}");

    public static string GetLanguage(CultureInfo culture) =>
        culture.TwoLetterISOLanguageName.Equals("pl", StringComparison.OrdinalIgnoreCase) ? "pl" : "en";

    public static string? NormalizePreference(string? language) => language?.Trim().ToLowerInvariant() switch
    {
        "en" => "en",
        "pl" => "pl",
        _ => null
    };

    public static void Initialize(CultureInfo systemUiCulture)
    {
        systemLanguage = GetLanguage(systemUiCulture);
        SetLanguage(null);
    }

    public static void SetLanguage(string? preference)
    {
        var language = NormalizePreference(preference) ?? systemLanguage;
        if (stringsDictionary is not null && language == activeLanguage) return;

        var uiCulture = CultureInfo.GetCultureInfo(language == "pl" ? "pl-PL" : "en-US");
        CultureInfo.DefaultThreadCurrentUICulture = uiCulture;
        Thread.CurrentThread.CurrentUICulture = uiCulture;

        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"/TournamentManager;component/Resources/Strings.{language}.xaml", UriKind.Relative)
        };
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        if (stringsDictionary is null)
        {
            dictionaries.Add(dictionary);
        }
        else
        {
            var index = dictionaries.IndexOf(stringsDictionary);
            if (index >= 0)
            {
                dictionaries.RemoveAt(index);
                dictionaries.Insert(index, dictionary);
            }
            else
            {
                dictionaries.Add(dictionary);
            }
        }

        stringsDictionary = dictionary;
        activeLanguage = language;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    public static MetroDialogSettings CreateDialogSettings() => new()
    {
        AffirmativeButtonText = Get("Common_Ok"),
        NegativeButtonText = Get("Common_Cancel"),
        ColorScheme = MetroDialogColorScheme.Theme
    };
}