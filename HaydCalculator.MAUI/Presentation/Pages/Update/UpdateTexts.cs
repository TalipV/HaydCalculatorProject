using System.Globalization;

namespace HaydCalculator.Presentation.Pages.Update;

/// <summary>
/// The texts of the update dialog, in German on a German device and in English everywhere else.
/// </summary>
public static class UpdateTexts
{
    private static bool IsGerman => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

    public static string Title => IsGerman ? "Update verfügbar" : "Update available";
    public static string OpenDownloadPage => IsGerman ? "Downloadseite öffnen" : "Open download page";
    public static string SkipVersion => IsGerman ? "Version überspringen" : "Skip this version";

    public static string Versions(string installedVersion, string newVersion)
    {
        return IsGerman
            ? $"Installiert: {installedVersion}\nNeu: {newVersion}"
            : $"Installed: {installedVersion}\nNew: {newVersion}";
    }
}
