using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProducerApi.Data;
using ProducerApi.Models;

namespace ProducerApi.Services;

public class DataTransferService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DataTransferService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ActivitySource _activitySource;

    public DataTransferService(
        IServiceProvider serviceProvider,
        ILogger<DataTransferService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _activitySource = new ActivitySource("ProducerApi.DataTransfer");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); // Initial delay to let services start

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var activity = _activitySource.StartActivity("TransferData", ActivityKind.Producer);
                activity?.SetTag("transfer.type", "scheduled");
                
                await TransferDataToConsumer(stoppingToken);
                
                activity?.SetTag("transfer.status", "success");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error transferring data to consumer");
                Activity.Current?.SetStatus(ActivityStatusCode.Error, ex.Message);
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); // Transfer every 30 seconds
        }
    }

    private async Task TransferDataToConsumer(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        using var activity = _activitySource.StartActivity("FetchActiveData", ActivityKind.Internal);
        
        var activeItems = await dbContext.DataItems
            .Where(d => d.IsActive)
            .ToListAsync(cancellationToken);

        activity?.SetTag("items.count", activeItems.Count);
        _logger.LogInformation("Fetched {Count} active items from database", activeItems.Count);

        if (activeItems.Any())
        {
            using var sendActivity = _activitySource.StartActivity("SendToConsumer", ActivityKind.Client);
            
            var httpClient = _httpClientFactory.CreateClient("ConsumerApi");
            var json = JsonSerializer.Serialize(activeItems);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            sendActivity?.SetTag("consumer.endpoint", "/api/data/batch");
            sendActivity?.SetTag("payload.size", json.Length);
            
            var response = await httpClient.PostAsync("/api/data/batch", content, cancellationToken);
            
            sendActivity?.SetTag("response.status_code", (int)response.StatusCode);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully sent {Count} items to consumer", activeItems.Count);
            }
            else
            {
                _logger.LogWarning("Failed to send data to consumer. Status: {StatusCode}", response.StatusCode);
                throw new HttpRequestException($"Failed to send data. Status: {response.StatusCode}");
            }
        }
    }
}