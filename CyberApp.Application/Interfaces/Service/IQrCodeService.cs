namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IQrCodeService
{
    /// <summary>Renders the text as a PNG QR code.</summary>
    byte[] GeneratePng(string content);
}
