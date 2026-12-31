using System.IO;
using System.Text.Json;

namespace Salon.Desktop.Services;

/// <summary>Settings from appsettings.json, next to the .exe.</summary>
public class AppConfig
{
    /// <summary>Shown in the window title, the side bar and on printed receipts.</summary>
    public string SalonName { get; set; } = "Salon";

    /// <summary>Currency symbol placed before amounts.</summary>
    public string Currency { get; set; } = "$";

    /// <summary>Where the API listens. On a second PC, put the address of the PC that runs the API.</summary>
    public string ApiBaseUrl { get; set; } = "http://localhost:5080";

    /// <summary>Start the API on this PC when it is not running yet.</summary>
    public bool AutoStartApi { get; set; } = true;

    /// <summary>Path of Salon.Api.exe. Empty = look in the "Api" folder next to this program.</summary>
    public string ApiExePath { get; set; } = "";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private static string SettingsFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SalonSystem", "settings.json");

    public static AppConfig Load()
    {
        try
        {
            string file = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(file)) return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(file), Json) ?? new AppConfig();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A broken settings file should not stop the program from opening; the defaults are used.
        }
        return new AppConfig();
    }

    /// <summary>The language the user picked last time ("en" or "ar").</summary>
    public static string LoadLanguage()
    {
        try
        {
            if (File.Exists(SettingsFile)) return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(SettingsFile), Json)?.Language == "ar" ? "ar" : "en";
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
        }
        return "en";
    }

    public static void SaveLanguage(string language)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(new UserSettings { Language = language }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember the language is not worth an error message.
        }
    }

    private sealed class UserSettings
    {
        public string Language { get; set; } = "en";
    }
}
