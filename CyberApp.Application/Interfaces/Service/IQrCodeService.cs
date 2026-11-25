namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IQrCodeService
{
    byte[] GeneratePng(string content);
}