namespace be.Features.Auth;

public sealed record AuthUser(Guid Id, string UserName, string DisplayName, string? PasswordHash, bool IsActive);
public sealed record AuthUserResponse(Guid Id, string UserName, string DisplayName);
public sealed record LoginRequest(string UserName, string Password);

public interface IAuthUserStore
{
    Task<AuthUser?> FindByNameAsync(string userName, CancellationToken ct);
    Task<AuthUser?> FindByIdAsync(Guid id, CancellationToken ct);
}
