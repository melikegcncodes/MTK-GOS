namespace MTKGOS.Application.Appearance;

public enum AppTheme { Light, Dark, Blue }

// Tema tercihi iş kayıtlarından ve API anahtarından ayrı tutulur.
public sealed record AppAppearance
{
    public AppTheme Theme { get; init; } = AppTheme.Light;

    public AppAppearance Validate()
    {
        if (!Enum.IsDefined(Theme)) throw new ArgumentException("Geçerli bir tema seçiniz.");
        return this;
    }
}
