using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ConsumerApi.Models;
using Xunit;

namespace OtelServiceConcat.Tests.IntegrationTests;

public class ConsumerApiTests : IClassFixture<WebApplicationFactory<ConsumerApi.Program>>
{
    private readonly WebApplicationFactory<ConsumerApi.Program> _factory;
    private readonly HttpClient _client;

    public ConsumerApiTests(WebApplicationFactory<ConsumerApi.Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_InitiallyReturnsEmptyList()
    {
        // Act
        var response = await _client.GetAsync("/api/data");

        // Assert
        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<List<CachedDataItem>>();
        Assert.NotNull(items);
        Assert.Empty(items);
    }

    [Fact]
    public async Task ReceiveBatch_ValidData_ReturnsSuccess()
    {
        // Arrange
        var batch = new List<CachedDataItem>
        {
            new CachedDataItem
            {
                Id = 1,
                Name = "Test Item 1",
                Description = "Description 1",
                Value = 10.5,
                Category = "Category A",
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                LastUpdated = DateTime.UtcNow
            },
            new CachedDataItem
            {
                Id = 2,
                Name = "Test Item 2",
                Description = "Description 2",
                Value = 20.5,
                Category = "Category B",
                IsActive = false,
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                LastUpdated = DateTime.UtcNow
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/data/batch", batch);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<dynamic>();
        Assert.NotNull(result);
    }

    [Fact]
    public async Task ReceiveBatch_EmptyBatch_ReturnsBadRequest()
    {
        // Arrange
        var emptyBatch = new List<CachedDataItem>();

        // Act
        var response = await _client.PostAsJsonAsync("/api/data/batch", emptyBatch);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_AfterBatch_ReturnsCorrectItem()
    {
        // Arrange
        var batch = new List<CachedDataItem>
        {
            new CachedDataItem
            {
                Id = 100,
                Name = "Specific Item",
                Description = "Specific Description",
                Value = 99.99,
                Category = "Special",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastUpdated = DateTime.UtcNow
            }
        };

        await _client.PostAsJsonAsync("/api/data/batch", batch);

        // Act
        var response = await _client.GetAsync("/api/data/100");

        // Assert
        response.EnsureSuccessStatusCode();
        var item = await response.Content.ReadFromJsonAsync<CachedDataItem>();
        Assert.NotNull(item);
        Assert.Equal(100, item.Id);
        Assert.Equal("Specific Item", item.Name);
    }

    [Fact]
    public async Task GetById_NonExistentId_ReturnsNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/data/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetStats_ReturnsStatistics()
    {
        // Arrange - Add some data first
        var batch = new List<CachedDataItem>
        {
            new CachedDataItem { Id = 1, Name = "Item 1", Category = "Cat1", IsActive = true },
            new CachedDataItem { Id = 2, Name = "Item 2", Category = "Cat1", IsActive = true },
            new CachedDataItem { Id = 3, Name = "Item 3", Category = "Cat2", IsActive = false }
        };
        await _client.PostAsJsonAsync("/api/data/batch", batch);

        // Act
        var response = await _client.GetAsync("/api/data/stats");

        // Assert
        response.EnsureSuccessStatusCode();
        var stats = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(stats);
        Assert.True(stats.ContainsKey("TotalItems"));
        Assert.True(stats.ContainsKey("Categories"));
    }

    [Fact]
    public async Task ClearCache_RemovesAllItems()
    {
        // Arrange - Add some data
        var batch = new List<CachedDataItem>
        {
            new CachedDataItem { Id = 1, Name = "Item 1", IsActive = true },
            new CachedDataItem { Id = 2, Name = "Item 2", IsActive = false }
        };
        await _client.PostAsJsonAsync("/api/data/batch", batch);

        // Act
        var clearResponse = await _client.DeleteAsync("/api/data/clear");
        clearResponse.EnsureSuccessStatusCode();

        // Assert - Verify cache is empty
        var getResponse = await _client.GetAsync("/api/data");
        var items = await getResponse.Content.ReadFromJsonAsync<List<CachedDataItem>>();
        Assert.NotNull(items);
        Assert.Empty(items);
    }

    [Fact]
    public async Task SwaggerUI_IsAccessible()
    {
        // Act
        var response = await _client.GetAsync("/swagger/index.html");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Swagger UI", content);
    }

    [Fact]
    public async Task HealthCheck_ReturnsHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", content);
    }
}