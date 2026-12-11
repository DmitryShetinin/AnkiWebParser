using Application.Abstractions;
using Core.Models.User;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class UserIdentityRepository(AppDbContext dbContext) : IUserIdentityRepository
{
    public async Task EnsureExistsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty", nameof(userId));

        var exists = await dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken);
        if (exists)
        {
            if (!await dbContext.Profiles.AnyAsync(profile => profile.UserId == userId, cancellationToken))
            {
                await dbContext.Profiles.AddAsync(Profile.Create(userId), cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            return;
        }

        await dbContext.Users.AddAsync(User.CreateIdentity(userId), cancellationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent request may have provisioned the same JWT subject.
            dbContext.ChangeTracker.Clear();
            if (!await dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken))
                throw;
        }
    }
}
