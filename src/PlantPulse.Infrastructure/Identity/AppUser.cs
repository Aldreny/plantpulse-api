using Microsoft.AspNetCore.Identity;

namespace PlantPulse.Infrastructure.Identity;

/// <summary>Operator or admin account. Password hashing and normalisation stay inside Identity.</summary>
public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
}
