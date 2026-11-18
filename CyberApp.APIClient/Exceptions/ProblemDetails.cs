using System.Text.Json.Serialization;

namespace CyberApp.APIClient.Exceptions;

public class ProblemDetails
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
    public string? Instance { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object?> Extensions { get; set; } = new();
}
