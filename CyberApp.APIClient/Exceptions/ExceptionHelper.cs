using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CyberApp.APIClient.Exceptions;

public static class ExceptionHelper
{
    public static async Task<(HttpStatusCode, string)> ExtractDetails(HttpResponseMessage response)
    {
        ProblemDetails? problemDetails = null;
        try
        {
            problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        }
        catch
        {
            problemDetails = new ProblemDetails
            {
                Title = "An error ocurred",
                Detail = await response.Content.ReadAsStringAsync(),
                Status = 500
            };
        }

        var errorMessage = problemDetails?.Detail
                           ?? problemDetails?.Title
                           ?? $"Request failed with status code {response.StatusCode}";

        return (response.StatusCode, errorMessage);
    }
}
