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
            if (settings.LogoFileName.Length > 0 && !File.Exists(LogoPath(settings.LogoFileName)))
                return (settings with { LogoFileName = "" }, "Kayıtlı logo bulunamadı. Görünüm penceresinden tekrar seçebilirsiniz.");
            return (settings, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return (new AppAppearance(), "Görünüm ayarları okunamadı; varsayılan görünüm açıldı. Mevcut ayar dosyası değiştirilmedi."); }
    }

    public void Save(AppAppearance settings)
    {
        settings = settings.Validate();
        if (settings.LogoFileName.Length > 0 && !File.Exists(LogoPath(settings.LogoFileName)))
            throw new ArgumentException("Seçili logo bulunamadı. Yeniden seçiniz veya kaldırınız.");
        Directory.CreateDirectory(directory);
        var temp = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, SettingsPath, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public string AddLogo(byte[] png)
    {
        if (png.Length is 0 or > 5 * 1024 * 1024) throw new ArgumentException("Logo en fazla 5 MB olabilir.");
        Directory.CreateDirectory(directory);
        var name = "logo-" + Guid.NewGuid().ToString("N") + ".png";
        File.WriteAllBytes(LogoPath(name), png);
        return name;
    }

    public string LogoPath(string name)
    {
        _ = (new AppAppearance { LogoFileName = name }).Validate();
        return Path.Combine(directory, name);
    }

    public void RemoveUnusedLogo(string name)
    {
        if (name.Length > 0 && File.Exists(LogoPath(name))) File.Delete(LogoPath(name));
    }
}
