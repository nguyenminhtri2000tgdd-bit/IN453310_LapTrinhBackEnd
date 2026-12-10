using System.Text.Json;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;

namespace EduHub.MiniApi.Caching;

/// <summary>Result of a cached read: the data plus whether it came from the cache (HIT) or the database (MISS).</summary>
public record CourseListResult(IReadOnlyList<CourseDto> Courses, bool FromCache);

/// <summary>
/// Cache-aside for the course list (slide "Cache danh sách khoá học EduHub").
/// Program.cs registers this class; it receives the repository, the cache and a logger.
/// </summary>
public sealed class CourseService(IEduHubRepository repo, IDistributedCache cache, ILogger<CourseService> logger)
{
    // With the "eduhub:" InstanceName prefix configured in Program.cs the real Redis key is eduhub:courses:list.
    public const string ListKey = "courses:list";

    // The list contains seat counts, so it must not stay stale for long: 60 seconds is short enough
    // that a missed invalidation heals quickly, and long enough to absorb a burst of reads.
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60),
    };

    public async Task<CourseListResult> GetCoursesAsync(CancellationToken ct = default)
    {
        // 1. Try the cache. A Redis outage must not take the API down.
        try
        {
            var json = await cache.GetStringAsync(ListKey, ct);
            if (json is not null)
            {
                var cached = JsonSerializer.Deserialize<List<CourseDto>>(json);
                if (cached is not null)
                    return new CourseListResult(cached, FromCache: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis read failed for key {Key}; falling back to the database.", ListKey);
        }

        // 2. MISS: read PostgreSQL.
        var courses = await repo.GetCoursesAsync(ct);

        // 3. Fill the cache (best effort).
        try
        {
            await cache.SetStringAsync(ListKey, JsonSerializer.Serialize(courses), CacheOptions, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis write failed for key {Key}; the response is served from the database.", ListKey);
        }

        // 4. Report MISS so the caller can answer X-Cache: MISS.
        return new CourseListResult(courses, FromCache: false);
    }

    public async Task InvalidateAsync(CancellationToken ct = default)
    {
        // A Redis error must not break the write: the TTL above limits how long stale data can live.
        try
        {
            await cache.RemoveAsync(ListKey, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis invalidation failed for key {Key}; cached data may be stale until the TTL expires.", ListKey);
        }
    }
}
