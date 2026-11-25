namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Bazowy url do ustawienia na produkcji. W środowisku deweloperskim może zostać puste, bo jest wybierane bezpośrednio z requestów.
/// </summary>
public sealed class PublicUrlOptions
{
    public const string PublicUrl = "PublicUrl";

    public string? BaseUrl { get; set; }
}