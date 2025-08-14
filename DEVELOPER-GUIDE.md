# Developer Guide - OtelServiceConcat

## 🚀 Getting Started

### Prerequisites
- **.NET 9.0 SDK** or later
- **Docker Desktop** (for containers)
- **Visual Studio 2022** / **VS Code** / **JetBrains Rider**
- **Git** for version control
- **PowerShell** or **Bash** for running scripts

### Initial Setup

1. **Clone the Repository**
```bash
git clone [repository-url]
cd otelserviceconcat
```

2. **Restore Dependencies**
```bash
cd OtelServiceConcat
dotnet restore OtelServiceConcat.slnx
```

3. **Build the Solution**
```bash
dotnet build OtelServiceConcat.slnx
```

4. **Run the Application**
```bash
cd OtelServiceConcat.AppHost
dotnet run
```

5. **Access the Services**
- Aspire Dashboard: https://localhost:17029
- Producer API: https://localhost:7049/swagger
- Consumer API: https://localhost:7062/swagger
- PgAdmin: http://localhost:5050

## 🏗️ Project Structure

```
OtelServiceConcat/
├── OtelServiceConcat.AppHost/        # Orchestration layer
│   ├── AppHost.cs                    # Service configuration
│   └── otel-collector-config.yaml    # OTel Collector config
├── ProducerApi/                      # Data producer service
│   ├── Controllers/                  # REST API endpoints
│   ├── Data/                        # EF Core context
│   ├── Models/                      # Domain models
│   ├── Services/                    # Background services
│   └── Program.cs                   # Service startup
├── ConsumerApi/                      # Data consumer service
│   ├── Controllers/                 # REST API endpoints
│   ├── Models/                     # Domain models
│   ├── Services/                   # Cache service
│   └── Program.cs                  # Service startup
├── OtelServiceConcat.ServiceDefaults/ # Shared configuration
│   └── Extensions.cs                # Common setup code
├── OtelServiceConcat.Tests/          # Test project
│   └── IntegrationTests/           # Integration tests
└── OtelServiceConcat.slnx           # Solution file
```

## 💻 Development Workflow

### 1. Making Code Changes

#### Adding a New Endpoint
```csharp
// In ProducerApi/Controllers/DataController.cs
[HttpGet("search")]
public async Task<ActionResult<IEnumerable<DataItem>>> Search(
    [FromQuery] string query)
{
    using var activity = _activitySource.StartActivity(
        "SearchData", ActivityKind.Server);
    activity?.SetTag("search.query", query);
    
    var results = await _context.DataItems
        .Where(d => d.Name.Contains(query))
        .ToListAsync();
    
    activity?.SetTag("search.results", results.Count);
    return Ok(results);
}
```

#### Adding Custom Telemetry
```csharp
// Add custom metric
public class DataCacheService
{
    private readonly Histogram<double> _operationDuration;
    
    public DataCacheService()
    {
        var meter = new Meter("ConsumerApi.Cache", "1.0");
        _operationDuration = meter.CreateHistogram<double>(
            "cache.operation.duration",
            unit: "ms",
            description: "Duration of cache operations");
    }
    
    public void RecordOperation(string operation, double duration)
    {
        _operationDuration.Record(duration,
            new KeyValuePair<string, object?>("operation", operation));
    }
}
```

### 2. Database Changes

#### Creating a Migration
```bash
cd OtelServiceConcat/ProducerApi

# Add a new migration
dotnet ef migrations add AddNewField

# Review the generated migration
# Located in Migrations/ folder

# Apply the migration
dotnet ef database update
```

#### Adding a New Entity
```csharp
// 1. Create the model
public class Metric
{
    public int Id { get; set; }
    public string Name { get; set; }
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
}

// 2. Add to DbContext
public class AppDbContext : DbContext
{
    public DbSet<DataItem> DataItems { get; set; }
    public DbSet<Metric> Metrics { get; set; } // New
}

// 3. Create and apply migration
```

### 3. Working with OpenTelemetry

#### Adding a New Activity Source
```csharp
// 1. Create the source
public class MyService
{
    private readonly ActivitySource _activitySource;
    
    public MyService()
    {
        _activitySource = new ActivitySource("MyService.Operations");
    }
    
    public async Task DoWork()
    {
        using var activity = _activitySource.StartActivity("DoWork");
        activity?.SetTag("work.type", "processing");
        // ... do work
    }
}

// 2. Register in ServiceDefaults/Extensions.cs
.WithTracing(tracing =>
{
    tracing.AddSource("MyService.Operations"); // Add this
})
```

#### Modifying Collector Configuration
```yaml
# In otel-collector-config.yaml
processors:
  transform/custom:
    trace_statements:
      - context: span
        statements:
          - set(attributes["environment"], "development")
          - set(attributes["version"], "1.0.0")

service:
  pipelines:
    traces:
      processors: [memory_limiter, batch, transform/custom]
```

### 4. Testing Your Changes

#### Running Unit Tests
```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific tests
dotnet test --filter "FullyQualifiedName~ProducerApiTests"
```

#### Manual Testing
```bash
# Use the test scripts
./test-api.ps1 -SkipSSLCheck  # Windows
./test-api.sh                  # Linux/Mac

# Or use curl
curl -k https://localhost:7049/api/data
```

## 🐛 Debugging

### Using Visual Studio
1. Open `OtelServiceConcat.slnx`
2. Set `OtelServiceConcat.AppHost` as startup project
3. Press F5 to debug
4. Set breakpoints in any service

### Using VS Code
1. Open the folder in VS Code
2. Use the `.vscode/launch.json` configuration
3. Press F5 to start debugging

### Debugging Telemetry

#### View Traces in Aspire Dashboard
1. Navigate to https://localhost:17029
2. Go to Traces tab
3. Filter by service or operation
4. Click on a trace for details

#### Check Collector Output
```bash
# View collector logs
docker logs otel-collector-[container-id]

# Access debug endpoints
curl http://localhost:55679/debug/tracez
curl http://localhost:13133/health
```

### Common Issues and Solutions

#### Database Connection Issues
```bash
# Check PostgreSQL is running
docker ps | grep postgres

# Test connection
docker exec [postgres-container] psql -U postgres -d appdb -c "\dt"

# Reset database
docker exec [postgres-container] psql -U postgres -c "DROP DATABASE appdb; CREATE DATABASE appdb;"
```

#### Service Not Starting
```bash
# Check port availability
netstat -an | findstr :7049

# Check for build errors
dotnet build --verbosity detailed

# Clear bin/obj folders
git clean -xfd
```

#### Missing Telemetry
```csharp
// Verify environment variables
var endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
Console.WriteLine($"OTLP Endpoint: {endpoint}");

// Check if ActivitySource is registered
// In ServiceDefaults/Extensions.cs
.WithTracing(tracing =>
{
    tracing.AddSource("YourSourceName"); // Must match
})
```

## 📦 Adding Dependencies

### Adding a NuGet Package
```bash
# To a specific project
cd OtelServiceConcat/ProducerApi
dotnet add package PackageName

# To all projects (add to each)
dotnet add package PackageName
```

### Common Packages You Might Need
```xml
<!-- For caching -->
<PackageReference Include="Microsoft.Extensions.Caching.StackExchangeRedis" />

<!-- For messaging -->
<PackageReference Include="RabbitMQ.Client" />
<PackageReference Include="MassTransit.RabbitMQ" />

<!-- For enhanced logging -->
<PackageReference Include="Serilog.AspNetCore" />
<PackageReference Include="Serilog.Sinks.OpenTelemetry" />

<!-- For API versioning -->
<PackageReference Include="Microsoft.AspNetCore.Mvc.Versioning" />
```

## 🔧 Configuration

### appsettings.json Structure
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "ConnectionStrings": {
    "appdb": "Host=localhost;Database=appdb;Username=postgres;Password=password"
  },
  "ServiceSettings": {
    "TransferInterval": "00:00:30",
    "CacheTTL": "00:05:00"
  }
}
```

### Environment-Specific Configuration
```csharp
// In Program.cs
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables()
    .AddUserSecrets<Program>();
```

## 🚢 Deployment

### Building Docker Images
```dockerfile
# Example Dockerfile for ProducerApi
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["ProducerApi/ProducerApi.csproj", "ProducerApi/"]
COPY ["OtelServiceConcat.ServiceDefaults/OtelServiceConcat.ServiceDefaults.csproj", "ServiceDefaults/"]
RUN dotnet restore "ProducerApi/ProducerApi.csproj"
COPY . .
WORKDIR "/src/ProducerApi"
RUN dotnet build "ProducerApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ProducerApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProducerApi.dll"]
```

### Docker Compose Deployment
```yaml
version: '3.8'
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data

  producer-api:
    build: ./ProducerApi
    environment:
      ConnectionStrings__appdb: Host=postgres;Database=appdb;Username=postgres;Password=${POSTGRES_PASSWORD}
      OTEL_EXPORTER_OTLP_ENDPOINT: http://otel-collector:4317
    depends_on:
      - postgres
      - otel-collector

  consumer-api:
    build: ./ConsumerApi
    environment:
      OTEL_EXPORTER_OTLP_ENDPOINT: http://otel-collector:4317
    depends_on:
      - otel-collector

  otel-collector:
    image: otel/opentelemetry-collector-contrib:latest
    volumes:
      - ./otel-collector-config.yaml:/etc/otel/config.yaml
    command: ["--config=/etc/otel/config.yaml"]

volumes:
  postgres_data:
```

## 📚 Best Practices

### Code Style
- Use async/await for all I/O operations
- Follow C# naming conventions
- Keep methods under 30 lines
- Use dependency injection
- Write self-documenting code

### Telemetry
- Add meaningful tags to activities
- Use semantic conventions
- Don't log sensitive data
- Keep cardinality low for metrics
- Use appropriate activity kinds

### Error Handling
```csharp
public async Task<IActionResult> GetData()
{
    try
    {
        using var activity = Activity.StartActivity("GetData");
        var data = await _service.GetDataAsync();
        return Ok(data);
    }
    catch (NotFoundException ex)
    {
        Activity.Current?.SetStatus(ActivityStatusCode.Error, ex.Message);
        _logger.LogWarning(ex, "Data not found");
        return NotFound();
    }
    catch (Exception ex)
    {
        Activity.Current?.SetStatus(ActivityStatusCode.Error, ex.Message);
        _logger.LogError(ex, "Unexpected error");
        return StatusCode(500, "Internal server error");
    }
}
```

### Performance
- Use IAsyncEnumerable for large datasets
- Implement pagination
- Cache frequently accessed data
- Use projection in EF Core queries
- Monitor memory usage

## 🤝 Contributing

### Before Submitting PR
1. Run all tests
2. Update documentation
3. Follow code style guidelines
4. Add tests for new features
5. Update CLAUDE.md if needed

### Commit Message Format
```
feat: Add new search endpoint
fix: Resolve cache timeout issue
docs: Update API documentation
test: Add integration tests for transfer service
refactor: Simplify cache service logic
```

## 📖 Resources

### Documentation
- [Project README](README.md)
- [Architecture Guide](ARCHITECTURE.md)
- [Testing Guide](TESTING.md)
- [OpenTelemetry Modifications](OTEL-MODIFICATIONS.md)

### External Resources
- [OpenTelemetry .NET](https://github.com/open-telemetry/opentelemetry-dotnet)
- [.NET Aspire Docs](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)
- [ASP.NET Core](https://docs.microsoft.com/en-us/aspnet/core/)

### Tools
- [Postman](https://www.postman.com/) - API testing
- [k6](https://k6.io/) - Load testing
- [Jaeger](https://www.jaegertracing.io/) - Distributed tracing
- [Grafana](https://grafana.com/) - Metrics visualization