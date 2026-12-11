using Application.Abstractions;

namespace Application.Features.Auth;

public sealed class EnsureLocalIdentityHandler(IUserIdentityRepository identities)
{
    public Task HandleAsync(Guid userId, CancellationToken cancellationToken = default) =>
        identities.EnsureExistsAsync(userId, cancellationToken);
}
