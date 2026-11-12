namespace CyberApp.Domain;

public partial class Login
{
    public int Id { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly Hour { get; set; }

    public string Ip { get; set; } = null!;

    public string Host { get; set; } = null!;

    public bool Result { get; set; }

    public string Username { get; set; } = null!;
}
