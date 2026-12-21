using System.Text.Json;
using MTKGOS.Application.Appearance;

namespace MTKGOS.Infrastructure.Appearance;

public sealed class AppearanceStore(string directory)
{
    public static string DefaultDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MTKGOS", "appearance");
    public string SettingsPath => Path.Combine(directory, "appearance.json");

    public (AppAppearance Settings, string? Warning) Load()
    {
        if (!File.Exists(SettingsPath)) return (new AppAppearance(), null);
        try
        {
            if (new FileInfo(SettingsPath).Length > 65536) throw new InvalidDataException();
            var settings = (JsonSerializer.Deserialize<AppAppearance>(File.ReadAllText(SettingsPath))
                ?? throw new InvalidDataException()).Validate();
            return (settings, null);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return (new AppAppearance(), "Görünüm ayarları okunamadı; varsayılan görünüm açıldı. Mevcut ayar dosyası değiştirilmedi."); }
    }

    public void Save(AppAppearance settings)
    {
        settings = settings.Validate();
        Directory.CreateDirectory(directory);
        var temp = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, SettingsPath, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

}
