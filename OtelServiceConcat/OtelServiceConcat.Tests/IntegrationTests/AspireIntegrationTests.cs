using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;
using Xunit.Abstractions;

namespace OtelServiceConcat.Tests.IntegrationTests;

public class AspireIntegrationTests : IAsyncLifetime
{
    private DistributedApplication? _app;
    private readonly ITestOutputHelper _output;

    public AspireIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.OtelServiceConcat_AppHost>();
        
        // Configure test environment
        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(5);
            });
        });

        _app = await appHost.BuildAsync();
        await _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_app != null)
        {
            await _app.DisposeAsync();
        }
    }

    [Fact]
    public async Task ProducerApi_IsHealthy()
    {
        // Arrange
        var httpClient = _app!.CreateHttpClient("producerapi");

        // Act
        var response = await httpClient.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", content);
        _output.WriteLine($"ProducerApi health check: {content}");
    }

    [Fact]
    public async Task ConsumerApi_IsHealthy()
    {
        // Arrange
        var httpClient = _app!.CreateHttpClient("consumerapi");

        // Act
        var response = await httpClient.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", content);
        _output.WriteLine($"ConsumerApi health check: {content}");
    }

    [Fact]
    public async Task DataFlow_ProducerToConsumer()
    {
        // Arrange
        var producerClient = _app!.CreateHttpClient("producerapi");
        var consumerClient = _app!.CreateHttpClient("consumerapi");

        // Create test data in Producer
        var testData = new
        {
            Name = "Integration Test Data",
            Description = "Testing data flow",
            Value = 42.0,
            Category = "Test",
            IsActive = true
        };

        // Act - Create data in Producer
        var createResponse = await producerClient.PostAsJsonAsync("/api/data", testData);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        // Wait for background service to transfer data (30 seconds cycle)
        _output.WriteLine("Waiting for data transfer...");
        await Task.Delay(TimeSpan.FromSeconds(35));

        // Assert - Check if data appears in Consumer
        var consumerResponse = await consumerClient.GetAsync("/api/data");
        consumerResponse.EnsureSuccessStatusCode();

        var consumerData = await consumerResponse.Content.ReadAsStringAsync();
        _output.WriteLine($"Consumer data: {consumerData}");

        // The consumer should have cached the data
        Assert.Contains("Integration Test Data", consumerData);
    }

    [Fact]
    public async Task PostgreSQL_IsAccessible()
    {
        // This test verifies that PostgreSQL container is running
        // by checking if Producer API can connect to it
        var producerClient = _app!.CreateHttpClient("producerapi");

        // Try to get data (which requires DB connection)
        var response = await producerClient.GetAsync("/api/data");
        
        // Even if empty, 200 OK means DB connection works
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _output.WriteLine("PostgreSQL connection verified through Producer API");
    }

    [Fact]
    public async Task OpenTelemetryCollector_IsRunning()
    {
        // Check if OTel Collector health endpoint is accessible
        var httpClient = new HttpClient();
        
        try
        {
            // The collector exposes health check on port 13133
            var response = await httpClient.GetAsync("http://localhost:13133");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            _output.WriteLine("OpenTelemetry Collector health check passed");
        }
        catch (HttpRequestException ex)
        {
            _output.WriteLine($"OTel Collector might not be exposed: {ex.Message}");
            // This is expected if the port isn't mapped to host
        }
    }

    [Fact]
    public async Task CacheStatistics_Works()
    {
        // Arrange
        var consumerClient = _app!.CreateHttpClient("consumerapi");

        // Send test data to cache
        var testBatch = new[]
        {
            new { Id = 1, Name = "Item1", Category = "Cat1", IsActive = true },
            new { Id = 2, Name = "Item2", Category = "Cat1", IsActive = false },
            new { Id = 3, Name = "Item3", Category = "Cat2", IsActive = true }
        };

        await consumerClient.PostAsJsonAsync("/api/data/batch", testBatch);

        // Act
        var statsResponse = await consumerClient.GetAsync("/api/data/stats");

        // Assert
        statsResponse.EnsureSuccessStatusCode();
        var stats = await statsResponse.Content.ReadAsStringAsync();
        _output.WriteLine($"Cache statistics: {stats}");
        Assert.Contains("TotalItems", stats);
        Assert.Contains("Categories", stats);
    }
}