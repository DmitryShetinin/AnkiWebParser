namespace Application.Abstractions;

public interface IUserIdentityRepository
{
    Task EnsureExistsAsync(Guid userId, CancellationToken cancellationToken = default);
}
