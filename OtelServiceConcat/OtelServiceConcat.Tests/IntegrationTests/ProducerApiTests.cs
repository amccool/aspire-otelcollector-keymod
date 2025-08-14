using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ProducerApi.Models;
using Xunit;

namespace OtelServiceConcat.Tests.IntegrationTests;

public class ProducerApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProducerApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_ReturnsSuccessStatusCode()
    {
        // Act
        var response = await _client.GetAsync("/api/data");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
    }

    [Fact]
    public async Task GetById_WithInvalidId_ReturnsNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/data/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidItem_ReturnsCreatedItem()
    {
        // Arrange
        var newItem = new DataItem
        {
            Name = "Integration Test Item",
            Description = "Created by integration test",
            Value = 123.45,
            Category = "Test",
            IsActive = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/data", newItem);

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdItem = await response.Content.ReadFromJsonAsync<DataItem>();
        Assert.NotNull(createdItem);
        Assert.Equal(newItem.Name, createdItem.Name);
        Assert.Equal(newItem.Description, createdItem.Description);
        Assert.Equal(newItem.Value, createdItem.Value);
        Assert.Equal(newItem.Category, createdItem.Category);
        Assert.Equal(newItem.IsActive, createdItem.IsActive);
        Assert.True(createdItem.Id > 0);
    }

    [Fact]
    public async Task Update_ExistingItem_ReturnsNoContent()
    {
        // Arrange
        var newItem = new DataItem
        {
            Name = "Item to Update",
            Description = "Original description",
            Value = 100.0,
            Category = "Test",
            IsActive = true
        };

        var createResponse = await _client.PostAsJsonAsync("/api/data", newItem);
        createResponse.EnsureSuccessStatusCode();
        var createdItem = await createResponse.Content.ReadFromJsonAsync<DataItem>();
        Assert.NotNull(createdItem);

        // Update the item
        createdItem.Description = "Updated description";
        createdItem.Value = 200.0;

        // Act
        var updateResponse = await _client.PutAsJsonAsync($"/api/data/{createdItem.Id}", createdItem);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        // Verify the update
        var getResponse = await _client.GetAsync($"/api/data/{createdItem.Id}");
        var updatedItem = await getResponse.Content.ReadFromJsonAsync<DataItem>();
        Assert.NotNull(updatedItem);
        Assert.Equal("Updated description", updatedItem.Description);
        Assert.Equal(200.0, updatedItem.Value);
    }

    [Fact]
    public async Task Delete_ExistingItem_ReturnsNoContent()
    {
        // Arrange
        var newItem = new DataItem
        {
            Name = "Item to Delete",
            Description = "Will be deleted",
            Value = 50.0,
            Category = "Test",
            IsActive = false
        };

        var createResponse = await _client.PostAsJsonAsync("/api/data", newItem);
        createResponse.EnsureSuccessStatusCode();
        var createdItem = await createResponse.Content.ReadFromJsonAsync<DataItem>();
        Assert.NotNull(createdItem);

        // Act
        var deleteResponse = await _client.DeleteAsync($"/api/data/{createdItem.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Verify deletion
        var getResponse = await _client.GetAsync($"/api/data/{createdItem.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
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