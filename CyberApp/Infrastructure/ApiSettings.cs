namespace CyberApp.Infrastructure;

public static class ApiSettings
{
    // Local development defaults. Replace this with the deployed HTTPS API host
    // when running on a physical device or using a published backend.
#if ANDROID
    public const string BaseAddress = "https://rema-jaggy-sincere.ngrok-free.dev";
#else
    public const string BaseAddress = "https://localhost:7081/";
#endif
}
