namespace PlantPulse.Application.Common.Interfaces;

public sealed record UserAccount(Guid Id, string Email, string FullName);

public interface IUserAccountService
{
    Task<UserAccount?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken = default);
}
