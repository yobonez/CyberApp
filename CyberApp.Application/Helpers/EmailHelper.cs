namespace CyberApp.ApplicationService.Helpers;

public static class EmailHelper
{
    public static string GetResetEmailContent(string url)
    {
        return $"""
            <b>CyberApp Projekt</b>

            <p>Dobry, <br>
            Rozpoczęto procedurę odzyskiwania hasła w aplikacji CyberApp.
            </p>

            <p>Aby zresetować hasło w aplikacji, proszę kliknąć na poniższy link:</p>
            
            <p>{url}</p>
            """;
    }
}
