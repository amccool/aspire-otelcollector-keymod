# OtelServiceConcat - OpenTelemetry Service Concatenation Project

A .NET Aspire solution demonstrating OpenTelemetry data collection, processing, and service-to-service communication with PostgreSQL database integration.

## 📋 Overview

This project demonstrates a microservices architecture with full OpenTelemetry instrumentation, featuring:
- Automated data transfer between services
- PostgreSQL database integration
- In-memory caching
- Comprehensive telemetry collection (traces, metrics, logs)
- OpenTelemetry Collector for data processing

## 🏗️ Architecture

```mermaid
graph LR
    DB[(PostgreSQL)] --> Producer[Producer API]
    Producer -->|Timer/30s| Consumer[Consumer API]
    Producer --> OTel[OTel Collector]
    Consumer --> OTel
    OTel --> Aspire[Aspire Dashboard]
    OTel --> Debug[Debug Console]
```

### Components

1. **PostgreSQL Database**: Persistent storage with PgAdmin interface
2. **Producer API**: Reads from database and sends data on timer
3. **Consumer API**: Receives and caches data in memory
4. **OpenTelemetry Collector**: Collects and exports telemetry
5. **Aspire Dashboard**: Visualization and monitoring

## 🚀 Quick Start

### Prerequisites
- .NET 9.0 SDK
- Docker Desktop (for containers)
- Visual Studio 2022 or VS Code (optional)

### Running the Application

```bash
# Build the solution
cd OtelServiceConcat
dotnet build OtelServiceConcat.slnx

# Run the Aspire host
cd OtelServiceConcat.AppHost
dotnet run
```

The Aspire dashboard will automatically open in your browser, showing all services and their status.

### Default URLs (when running)
- **Aspire Dashboard**: https://localhost:17035
- **Producer API**: https://localhost:7xxx/swagger
- **Consumer API**: https://localhost:7yyy/swagger
- **PgAdmin**: http://localhost:5050
- **OTel Collector Health**: http://localhost:13133
- **OTel Collector ZPages**: http://localhost:55679

## 📁 Project Structure

```
OtelServiceConcat/
├── OtelServiceConcat.AppHost/          # Aspire orchestration
│   ├── AppHost.cs                      # Service configuration
│   └── otel-collector-config.yaml      # OTel Collector config
├── ProducerApi/                        # Producer service
│   ├── Controllers/                    # API endpoints
│   ├── Data/                          # EF Core context
│   ├── Models/                        # Data models
│   ├── Services/                      # Background services
│   └── Program.cs                     # Service configuration
├── ConsumerApi/                        # Consumer service
│   ├── Controllers/                   # API endpoints
│   ├── Models/                       # Data models
│   ├── Services/                     # Cache service
│   └── Program.cs                    # Service configuration
├── OtelServiceConcat.ServiceDefaults/  # Shared configuration
│   └── Extensions.cs                  # OpenTelemetry setup
└── OtelServiceConcat.slnx             # Solution file

```

## 🔧 Configuration

### Environment Variables

The AppHost configures these OpenTelemetry environment variables for each service:

```yaml
OTEL_EXPORTER_OTLP_ENDPOINT: http://localhost:4317
OTEL_EXPORTER_OTLP_PROTOCOL: grpc
OTEL_SERVICE_NAME: [service-name]
OTEL_METRICS_EXPORTER: otlp
OTEL_TRACES_EXPORTER: otlp
OTEL_LOGS_EXPORTER: otlp
```

### OpenTelemetry Collector Configuration

Edit `OtelServiceConcat.AppHost/otel-collector-config.yaml` to modify:
- Receivers (OTLP HTTP/gRPC)
- Processors (batch, memory limiter)
- Exporters (debug, Aspire)
- Pipeline configuration

## 📊 Features

### Producer API
- **CRUD Operations**: Full data management endpoints
- **Background Service**: Automatic data transfer every 30 seconds
- **EF Core Integration**: PostgreSQL with migrations
- **Custom Telemetry**: Activity sources for tracing

### Consumer API
- **Batch Reception**: Accepts bulk data transfers
- **In-Memory Cache**: Fast data access with statistics
- **Cache Management**: Clear and inspect cache
- **Custom Metrics**: Cache hit/miss rates, item counts

### OpenTelemetry Instrumentation
- **Traces**: ASP.NET Core, HTTP Client, EF Core, custom activities
- **Metrics**: Runtime, HTTP, custom business metrics
- **Logs**: Structured logging with correlation

## 🛠️ Development

### Adding New Features

1. **Modify Data Processing**:
   - Edit `ProducerApi/Services/DataTransferService.cs` for transfer logic
   - Update `ConsumerApi/Services/DataCacheService.cs` for caching behavior

2. **Add OTel Processors**:
   - Edit `otel-collector-config.yaml`
   - Add processors like `transform`, `filter`, or `attributes`

3. **Custom Telemetry**:
   ```csharp
   // Add custom activity
   using var activity = _activitySource.StartActivity("CustomOperation");
   activity?.SetTag("custom.tag", value);
   
   // Add custom metric
   _counter.Add(1, new KeyValuePair<string, object?>("dimension", value));
   ```

### Database Migrations

```bash
# Create a new migration
cd OtelServiceConcat/ProducerApi
dotnet ef migrations add MigrationName

# Update database
dotnet ef database update
```

## 📝 API Endpoints

### Producer API
- `GET /api/data` - Get all data items
- `GET /api/data/{id}` - Get specific item
- `POST /api/data` - Create new item
- `PUT /api/data/{id}` - Update item
- `DELETE /api/data/{id}` - Delete item

### Consumer API
- `POST /api/data/batch` - Receive data batch
- `GET /api/data` - Get all cached items
- `GET /api/data/{id}` - Get cached item by ID
- `GET /api/data/stats` - Get cache statistics
- `DELETE /api/data/clear` - Clear cache

## 🔍 Monitoring

### Aspire Dashboard
- Service health and status
- Distributed traces
- Metrics visualization
- Log aggregation
- Resource consumption

### Custom Metrics Available
- `cache.items.added` - Items added to cache
- `cache.items.retrieved` - Items retrieved
- `cache.items.total` - Total cached items
- Custom trace spans for all operations

## 🐛 Troubleshooting

### Common Issues

1. **Port Conflicts**: 
   - Check if ports 4317, 4318, 5432, 5050 are available
   - Modify ports in `launchSettings.json` if needed

2. **Database Connection**:
   - Ensure Docker is running
   - Check PostgreSQL container logs in Aspire dashboard

3. **No Data Transfer**:
   - Verify Producer API has active items (`IsActive = true`)
   - Check logs for connection errors
   - Ensure Consumer API is running

### Debugging

```bash
# View all containers
docker ps

# Check specific service logs
docker logs [container-name]

# Access PostgreSQL directly
docker exec -it [postgres-container] psql -U postgres
```

## 📚 Resources

- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [OpenTelemetry .NET](https://github.com/open-telemetry/opentelemetry-dotnet)
- [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/)
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)

## 📄 License

This project is for demonstration purposes. Modify and use as needed for your OpenTelemetry experiments.

## 🔮 Future Enhancements

- [ ] Add message queue (RabbitMQ/Kafka) for reliable delivery
- [ ] Implement data transformation in OTel Collector
- [ ] Add Grafana/Prometheus for metrics visualization
- [ ] Implement data persistence in Consumer API
- [ ] Add authentication and authorization
- [ ] Create Kubernetes deployment manifests
- [ ] Add integration tests
- [ ] Implement circuit breaker pattern