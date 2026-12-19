using Microsoft.AspNetCore.Identity;
using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Infrastructure.Identity;

namespace PlantPulse.Infrastructure.Security;

public sealed class IdentityUserAccountService : IUserAccountService
{
    private readonly UserManager<AppUser> _users;

    public IdentityUserAccountService(UserManager<AppUser> users) => _users = users;

    public async Task<UserAccount?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user is null)
        {
            return null;
        }

        var valid = await _users.CheckPasswordAsync(user, password);
        return valid ? new UserAccount(user.Id, user.Email ?? string.Empty, user.FullName) : null;
    }

    public async Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(id.ToString());
        return user is null ? null : new UserAccount(user.Id, user.Email ?? string.Empty, user.FullName);
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Array.Empty<string>();
        }

        return (await _users.GetRolesAsync(user)).ToList();
    }
}
