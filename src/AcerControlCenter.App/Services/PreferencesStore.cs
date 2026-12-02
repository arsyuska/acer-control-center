using System.Globalization;
using System.IO;
using System.Text.Json;

namespace AcerControlCenter.App.Services;

public sealed class Preferences
{
    public bool DarkTheme { get; set; } = true;
    public string Language { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "uk" ? "uk" : "en";
    public int Page { get; set; }
}

/// <summary>Preferences live in memory; the file is only touched at start and when something changes.</summary>
public static class PreferencesStore
{
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AcerControlCenter");

    private static readonly string FilePath = Path.Combine(Folder, "preferences.json");

    public static Preferences Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FilePath)) ?? new Preferences();
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
        }

        return new Preferences();
    }

    public static void Save(Preferences preferences)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(preferences));
            File.Move(temporary, FilePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
