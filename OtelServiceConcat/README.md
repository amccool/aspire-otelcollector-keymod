# OtelServiceConcat Solution

## Quick Commands

```bash
# Build everything
dotnet build OtelServiceConcat.slnx

# Run the application
cd OtelServiceConcat.AppHost
dotnet run

# Run with specific launch profile
dotnet run --launch-profile https

# Clean and rebuild
dotnet clean OtelServiceConcat.slnx
dotnet build OtelServiceConcat.slnx
```

## Project Components

### OtelServiceConcat.AppHost
The Aspire orchestrator that manages all services and containers.

**Key Files:**
- `AppHost.cs` - Service registration and configuration
- `otel-collector-config.yaml` - OpenTelemetry Collector configuration

**Responsibilities:**
- Starts PostgreSQL with PgAdmin
- Configures OpenTelemetry Collector
- Manages service dependencies
- Sets environment variables

### ProducerApi
Web API that produces data from PostgreSQL.

**Features:**
- Entity Framework Core with PostgreSQL
- Background service for scheduled data transfer
- RESTful CRUD operations
- Custom OpenTelemetry instrumentation

**Key Components:**
- `Data/AppDbContext.cs` - Database context
- `Models/DataItem.cs` - Data model
- `Services/DataTransferService.cs` - Timer-based transfer service
- `Controllers/DataController.cs` - REST endpoints

### ConsumerApi
Web API that consumes and caches data.

**Features:**
- In-memory caching with IMemoryCache
- Batch data reception
- Cache statistics and management
- Custom metrics for monitoring

**Key Components:**
- `Models/CachedDataItem.cs` - Cache data model
- `Services/DataCacheService.cs` - Cache management
- `Controllers/DataController.cs` - REST endpoints

### OtelServiceConcat.ServiceDefaults
Shared configuration for all services.

**Features:**
- OpenTelemetry configuration
- Health checks setup
- Service discovery
- HTTP resilience

**Configuration Includes:**
- Custom activity sources
- Custom meters
- EF Core instrumentation
- OTLP export configuration

## Data Flow

1. **Initialization**
   - PostgreSQL starts with seed data
   - Services register with Aspire
   - OTel Collector begins listening

2. **Data Production** (every 30 seconds)
   - Producer queries active items from PostgreSQL
   - Serializes data to JSON
   - Sends POST request to Consumer

3. **Data Consumption**
   - Consumer receives batch
   - Stores in memory cache with TTL
   - Updates metrics

4. **Telemetry Flow**
   - Services emit traces/metrics/logs
   - Collector receives via OTLP
   - Exports to Aspire dashboard and debug console

## Configuration Files

### appsettings.json Structure
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "appdb": "Configured by Aspire",
    "consumerapi": "Configured by Aspire"
  }
}
```

### OTel Collector Pipeline
```yaml
service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [memory_limiter, batch]
      exporters: [debug, otlphttp/aspire]
    metrics:
      receivers: [otlp]
      processors: [memory_limiter, batch]
      exporters: [debug, otlphttp/aspire]
    logs:
      receivers: [otlp]
      processors: [memory_limiter, batch]
      exporters: [debug, otlphttp/aspire]
```

## Extending the Solution

### Adding New Data Processors

1. **In OTel Collector Config:**
```yaml
processors:
  transform/custom:
    metric_statements:
      - context: datapoint
        statements:
          - set(attributes["environment"], "production")
```

2. **In Service Code:**
```csharp
// Add custom activity
using var activity = Activity.StartActivity("ProcessData");
activity?.SetTag("data.count", items.Count);
activity?.AddEvent(new ActivityEvent("DataProcessed"));

// Add custom metric
var meter = new Meter("MyService.Metrics");
var counter = meter.CreateCounter<long>("items_processed");
counter.Add(1, new("status", "success"));
```

### Adding Database Migrations

```bash
cd ProducerApi

# Add migration
dotnet ef migrations add AddNewField

# Update database
dotnet ef database update

# Generate SQL script
dotnet ef migrations script
```

### Modifying Transfer Schedule

Edit `ProducerApi/Services/DataTransferService.cs`:
```csharp
// Change from 30 seconds to 1 minute
await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
```

## Monitoring & Debugging

### View Service Logs
```bash
# In Aspire Dashboard
# Navigate to Console logs tab

# Or use Docker
docker logs otelserviceconcat-producerapi-1
docker logs otelserviceconcat-consumerapi-1
```

### Database Access
```bash
# Connect to PostgreSQL
docker exec -it [postgres-container] psql -U postgres -d appdb

# Common queries
SELECT * FROM "DataItems";
SELECT COUNT(*) FROM "DataItems" WHERE "IsActive" = true;
```

### Test Endpoints
```bash
# Producer API
curl https://localhost:7001/api/data
curl -X POST https://localhost:7001/api/data -H "Content-Type: application/json" -d '{"name":"Test","description":"Test","value":100,"category":"Test","isActive":true}'

# Consumer API  
curl https://localhost:7002/api/data
curl https://localhost:7002/api/data/stats
```

## Troubleshooting

### Build Issues
```bash
# Clear NuGet cache
dotnet nuget locals all --clear

# Restore packages
dotnet restore OtelServiceConcat.slnx

# Rebuild
dotnet build OtelServiceConcat.slnx --no-restore
```

### Runtime Issues

**PostgreSQL Connection Failed:**
- Ensure Docker is running
- Check connection string in Aspire dashboard
- Verify PostgreSQL container is healthy

**No Data Transfer:**
- Check Producer API logs for errors
- Verify Consumer API is reachable
- Ensure active items exist in database

**Missing Telemetry:**
- Verify OTEL_EXPORTER_OTLP_ENDPOINT is set
- Check OTel Collector is running
- Review collector logs for errors

## Performance Considerations

- **Cache TTL**: Currently 5 minutes sliding, 1 hour absolute
- **Transfer Interval**: 30 seconds (configurable)
- **Batch Size**: No limit (consider adding for large datasets)
- **Memory Cache**: No size limit (monitor memory usage)

## Security Notes

- Database uses default credentials (change for production)
- No authentication on APIs (add JWT/OAuth for production)
- OTel Collector exposed without auth (secure for production)
- Sensitive data in logs (implement filtering)