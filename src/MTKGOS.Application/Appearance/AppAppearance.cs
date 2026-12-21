namespace MTKGOS.Application.Appearance;

public enum AppTheme { Light, Dark, Blue }

// Görünüm tercihleri iş kayıtlarından ve API anahtarından ayrı tutulur.
public sealed record AppAppearance
{
    public string ApplicationName { get; init; } = "MTK-GOS";
    public string Tagline { get; init; } = "YEDEK PARÇA YÖNETİMİ";
    public AppTheme Theme { get; init; } = AppTheme.Light;
    public int AccentArgb { get; init; } = unchecked((int)0xff2563eb);
    public string LogoFileName { get; init; } = "";

    public AppAppearance Validate()
    {
        var name = ApplicationName?.Trim() ?? "";
        var tagline = Tagline?.Trim() ?? "";
        if (name.Length is < 2 or > 32 || name.Any(char.IsControl))
            throw new ArgumentException("Uygulama adı 2–32 karakter olmalı ve satır sonu içermemelidir.");
        if (tagline.Length > 48 || tagline.Any(char.IsControl))
            throw new ArgumentException("Alt başlık en fazla 48 karakter olmalıdır.");
        if (!Enum.IsDefined(Theme) || (uint)AccentArgb >> 24 != 255)
            throw new ArgumentException("Tema veya vurgu rengi geçersiz.");
        var logo = LogoFileName ?? "";
        if (logo.Length > 0 && (logo.Length != 41 || !logo.StartsWith("logo-") || !logo.EndsWith(".png") ||
            !Guid.TryParseExact(logo[5..^4], "N", out _)))
            throw new ArgumentException("Logo dosyası uygulamanın logo klasöründen seçilmelidir.");
        return this with { ApplicationName = name, Tagline = tagline, LogoFileName = logo };
    }
}
