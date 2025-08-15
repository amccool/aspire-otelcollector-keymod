using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ProducerApi.Data;
using ProducerApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (includes OpenTelemetry)
builder.AddServiceDefaults();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure Entity Framework with PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("appdb");
    options.UseNpgsql(connectionString);
});

// Configure HttpClient for Consumer API using Aspire service discovery
builder.Services.AddHttpClient("ConsumerApi", (serviceProvider, client) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var consumerApiUrl = configuration.GetConnectionString("consumerapi");
    if (!string.IsNullOrEmpty(consumerApiUrl))
    {
        client.BaseAddress = new Uri(consumerApiUrl);
    }
    else
    {
        // Fallback: try to get from services__consumerapi__https__0 (Aspire naming convention)
        var httpsEndpoint = configuration["services:consumerapi:https:0"];
        var httpEndpoint = configuration["services:consumerapi:http:0"];
        
        if (!string.IsNullOrEmpty(httpsEndpoint))
        {
            client.BaseAddress = new Uri(httpsEndpoint);
        }
        else if (!string.IsNullOrEmpty(httpEndpoint))
        {
            client.BaseAddress = new Uri(httpEndpoint);
        }
    }
});

// Register background service for data transfer
builder.Services.AddHostedService<DataTransferService>();

// Register ActivitySource for custom telemetry
builder.Services.AddSingleton(new ActivitySource("ProducerApi"));

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created and migrations are applied with retry logic
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = app.Logger;
    var maxRetries = 10;
    var delay = TimeSpan.FromSeconds(2);
    
    for (int retry = 0; retry < maxRetries; retry++)
    {
        try
        {
            await dbContext.Database.EnsureCreatedAsync();
            logger.LogInformation("Database ensured created successfully");
            break;
        }
        catch (Exception ex) when (retry < maxRetries - 1)
        {
            logger.LogWarning(ex, "Database not ready yet, retrying in {Delay}s (attempt {Retry}/{MaxRetries})", delay.TotalSeconds, retry + 1, maxRetries);
            await Task.Delay(delay);
            delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 1.5); // Exponential backoff
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create database after {MaxRetries} attempts", maxRetries);
            throw;
        }
    }
}

app.Run();
