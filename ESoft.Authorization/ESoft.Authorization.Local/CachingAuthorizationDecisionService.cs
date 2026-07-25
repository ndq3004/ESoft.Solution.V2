using System.Collections.Concurrent;
using ESoft.Authorization.Abstractions;

namespace ESoft.Authorization.Local;

public sealed class CachingAuthorizationDecisionService(
    LocalAuthorizationDecisionService inner,
    IAuthorizationCacheKeyFactory cacheKeyFactory,
    LocalAuthorizationOptions options)
    : IAuthorizationDecisionService
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache =
        new(StringComparer.Ordinal);

    public async Task<AuthorizationDecision> AuthorizeAsync(
        AuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (options.CacheDuration <= TimeSpan.Zero || !CanCache(request))
            return await inner.AuthorizeAsync(request, cancellationToken);

        var key = cacheKeyFactory.Create(request, options.PolicyVersion).Value;
        if (_cache.TryGetValue(key, out var cached) && cached.ExpiresAtUtc > DateTimeOffset.UtcNow)
            return cached.Decision;

        var decision = await inner.AuthorizeAsync(request, cancellationToken);
        _cache[key] = new CacheEntry(decision, DateTimeOffset.UtcNow.Add(options.CacheDuration));
        return decision;
    }

    private static bool CanCache(AuthorizationRequest request) =>
        request.Resource is null
        || request.Context.ContainsKey(AuthorizationContextKeys.ResourceVersion)
        || request.Resource.Attributes.ContainsKey(AuthorizationContextKeys.ResourceVersion);

    private sealed record CacheEntry(
        AuthorizationDecision Decision,
        DateTimeOffset ExpiresAtUtc);
}
