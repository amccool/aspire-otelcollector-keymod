# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a .NET Aspire project demonstrating OpenTelemetry service concatenation with:
- PostgreSQL database
- Producer API that reads from PostgreSQL and sends data on a timer
- Consumer API that caches received data
- OpenTelemetry Collector for telemetry export
- Full OpenTelemetry instrumentation (traces, metrics, logs)

## Commands

### Build and Run
```bash
# Build the solution
dotnet build OtelServiceConcat/OtelServiceConcat.slnx

# Run the Aspire application
cd OtelServiceConcat/OtelServiceConcat.AppHost
dotnet run

# Run with dashboard
dotnet run --launch-profile https
```

### Database Operations
```bash
# Create migrations (if using EF migrations instead of EnsureCreated)
cd OtelServiceConcat/ProducerApi
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Testing
```bash
# Run all tests (when tests are added)
dotnet test OtelServiceConcat/OtelServiceConcat.slnx

# Test Producer API endpoints
curl https://localhost:7XXX/api/data
curl -X POST https://localhost:7XXX/api/data -H "Content-Type: application/json" -d '{"name":"Test","description":"Test item","value":123.45,"category":"Test","isActive":true}'

# Test Consumer API endpoints
curl https://localhost:7YYY/api/data
curl https://localhost:7YYY/api/data/stats
```

## Architecture

### Service Communication Flow
1. **ProducerApi** reads data from PostgreSQL database
2. **DataTransferService** (background service) sends active items to ConsumerApi every 30 seconds
3. **ConsumerApi** receives data batches and stores them in memory cache
4. All services export telemetry to OpenTelemetry Collector
5. Collector exports to Aspire dashboard and console (debug exporter)

### Key Components

#### ProducerApi
- **AppDbContext**: Entity Framework context for PostgreSQL
- **DataController**: CRUD operations for data items
- **DataTransferService**: Background service that periodically sends data to Consumer
- Custom ActivitySource for distributed tracing

#### ConsumerApi
- **DataCacheService**: In-memory cache with metrics
- **DataController**: Receives data batches and provides cache statistics
- Custom metrics (items added, retrieved, total count)

#### ServiceDefaults
- Configures OpenTelemetry for all services
- Adds custom activity sources and meters
- Includes Entity Framework Core instrumentation
- Sets up OTLP export to collector

#### AppHost
- Orchestrates all services using Aspire
- Configures PostgreSQL with PgAdmin
- Sets up OpenTelemetry Collector with custom configuration
- Manages service dependencies and environment variables

### OpenTelemetry Configuration

The solution uses comprehensive OpenTelemetry instrumentation:
- **Traces**: ASP.NET Core, HTTP Client, Entity Framework Core, custom activities
- **Metrics**: ASP.NET Core, HTTP Client, Runtime, custom meters
- **Logs**: Structured logging with OpenTelemetry

Custom telemetry sources:
- ProducerApi.DataTransfer
- ProducerApi.DataController
- ConsumerApi.DataCache
- ConsumerApi.DataController

## Development Guidelines

### Adding New Features
1. Maintain OpenTelemetry instrumentation for new components
2. Use ActivitySource for custom traces
3. Use Meter for custom metrics
4. Follow existing patterns for dependency injection

### Modifying OpenTelemetry Data
The OpenTelemetry Collector configuration (otel-collector-config.yaml) can be modified to:
- Add processors for data transformation
- Configure different exporters
- Filter or sample telemetry data
- Add attributes or modify spans/metrics

### Service Discovery
Services use Aspire's built-in service discovery. Connection strings are automatically configured through the AppHost references.

### Database Changes
The solution uses EnsureCreated for simplicity. For production:
1. Switch to EF Core migrations
2. Remove EnsureCreatedAsync from Program.cs
3. Use dotnet ef commands for schema management