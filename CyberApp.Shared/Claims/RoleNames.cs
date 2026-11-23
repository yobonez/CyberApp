namespace CyberApp.Shared.Claims;

/// <summary>
/// RBAC roles (variant 3: Administrator, Redaktor, Czytelnik).
/// Permissions are attached to roles, roles are attached to users.
/// </summary>
public static class RoleNames
{
    public const string Administrator = "Administrator";
    public const string Redactor = "Redactor";
    public const string Reader = "Reader";

    public static readonly string[] All = [Administrator, Redactor, Reader];

    public static bool IsValid(string? role) =>
        All.Contains(role, StringComparer.Ordinal);
}
