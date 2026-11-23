using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Models;
using CyberApp.Shared.Errors;

namespace CyberApp.ApplicationService.Helpers;

/// <summary>Turns Identity failures into a client-safe validation error (field -> messages).</summary>
public static class IdentityErrorMapper
{
    public static ValidationException ToValidationException(IdentityOutcome outcome, string passwordField = "password")
    {
        var fields = new Dictionary<string, List<string>>();
        var hasPasswordError = false;

        foreach (var error in outcome.Errors)
        {
            string field;
            if (error.Code.StartsWith("Password", StringComparison.Ordinal) ||
                error.Code.Contains("Password", StringComparison.Ordinal))
            {
                field = passwordField;
                hasPasswordError = true;
            }
            else if (error.Code.Contains("UserName", StringComparison.Ordinal))
                field = "userName";
            else if (error.Code.Contains("Email", StringComparison.Ordinal))
                field = "email";
            else
                field = "request";

            if (!fields.TryGetValue(field, out var list))
                fields[field] = list = [];
            list.Add(error.Description);
        }

        var errors = fields.ToDictionary(f => f.Key, f => f.Value.ToArray());
        return new ValidationException(errors, hasPasswordError ? ErrorCodes.PasswordPolicy : ErrorCodes.Validation);
    }
}
