using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    [Fact]
    public async Task GetCourses_GoiHaiLan_LanDauMissLanSauHit()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostDangKyThanhCong_LamGetSauThanhMiss()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.GetAsync("/api/v1/courses");
        var cached = await client.GetAsync("/api/v1/courses");
        Assert.Equal("HIT", cached.Headers.GetValues("X-Cache").Single());

        // Act
        var post = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { MemberId = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        var after = await client.GetAsync("/api/v1/courses");
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
        Assert.Equal(2, factory.Repository.CoursesQueryCount);
    }

    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://evil.example.com", false)]
    public async Task PreflightOptions_ChiChoPhepSpa(string origin, bool allowed)
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses/1/registrations");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Content-Type");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed)
            Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task PostQuaNhieuLan_Tra429ProblemDetails()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act: the "writes" policy allows 5 requests per window, so the 6th must be rejected.
        HttpResponseMessage last = null!;
        for (var i = 0; i < 6; i++)
            last = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { MemberId = 5 });

        // Assert
        Assert.Equal((HttpStatusCode)429, last.StatusCode);
        Assert.Equal("application/problem+json", last.Content.Headers.ContentType?.MediaType);
    }
}
