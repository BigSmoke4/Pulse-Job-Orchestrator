using Microsoft.AspNetCore.Identity;

namespace Pulse.Modules.Identity.Domain;

public static class PulseRoles
{
    public const string Administrator = "Administrator";
    public const string Operator = "Operator";
    public const string Viewer = "Viewer";

    public static readonly string[] All = { Administrator, Operator, Viewer };
}

public class PulseUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}

public class PulseRole : IdentityRole
{
}
