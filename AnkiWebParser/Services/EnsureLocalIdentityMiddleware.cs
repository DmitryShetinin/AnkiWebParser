using Application.Abstractions;
using Application.Features.Auth;
using Microsoft.Extensions.Caching.Memory;

namespace AnkiWebParser.Services;

public sealed class EnsureLocalIdentityMiddleware(RequestDelegate next)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(15);

    public async Task InvokeAsync(
        HttpContext context,
        ICurrentUserService currentUser,
        EnsureLocalIdentityHandler ensureIdentity,
        IMemoryCache cache)
    {
        if (currentUser.IsAuthenticated && currentUser.UserId is Guid userId)
        {
            var cacheKey = $"anki:user-identity:{userId:D}";
            if (!cache.TryGetValue(cacheKey, out _))
            {
                await ensureIdentity.HandleAsync(userId, context.RequestAborted);
                cache.Set(cacheKey, true, CacheDuration);
            }
        }

        await next(context);
    }
}
