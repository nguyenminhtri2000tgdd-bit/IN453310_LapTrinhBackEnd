using EduHub.MiniApi;
using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>Cache-aside behaviour of CourseService, with Moq for the repository and a memory cache.</summary>
public class CourseServiceTests
{
    private readonly Mock<IEduHubRepository> _repo = new();
    private readonly IDistributedCache _cache =
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    public CourseServiceTests()
    {
        _repo.Setup(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CourseDto(1, "Lập trình Web", 40, 3)]);
    }

    private CourseService CreateService() =>
        new(_repo.Object, _cache, NullLogger<CourseService>.Instance);

    [Fact]
    public async Task GetCoursesAsync_GoiHaiLan_ChiQueryDbMotLan()
    {
        // Arrange
        var service = CreateService();

        // Act
        var first = await service.GetCoursesAsync();
        var second = await service.GetCoursesAsync();

        // Assert
        Assert.False(first.FromCache);   // MISS
        Assert.True(second.FromCache);   // HIT
        _repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InvalidateAsync_SauKhiXoa_LanDocSauLaMiss()
    {
        // Arrange
        var service = CreateService();
        await service.GetCoursesAsync();

        // Act
        await service.InvalidateAsync();
        var after = await service.GetCoursesAsync();

        // Assert
        Assert.False(after.FromCache);
        _repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
