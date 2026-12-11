using Microsoft.AspNetCore.Identity;

namespace MobileHomes.Infrastructure.Identity;

/// <summary>Identity user with the extra fields MobileHomes needs. UserName is the email.</summary>
public sealed class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
}

/// <summary>Extra claims in the login cookie.</summary>
public static class AppClaimTypes
{
    public const string DisplayName = "mh:display_name";
    public const string MustChangePassword = "mh:must_change_password";
}
