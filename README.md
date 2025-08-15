# OtelServiceConcat - OpenTelemetry Collector Key Modification Demo

A .NET Aspire solution demonstrating OpenTelemetry collector configurations for modifying keys and service names, featuring service-to-service communication with PostgreSQL database integration.

## 📋 Overview

This project demonstrates OpenTelemetry collector configuration for key modification, specifically showcasing:
- **Service Name Concatenation**: Automatically append deployment environment to service names
- Automated data transfer between services
- PostgreSQL database integration
- In-memory caching
- Comprehensive telemetry collection (traces, metrics, logs)
- OpenTelemetry Collector with transform processors

## 🔧 Key Modification Features

### Service Name Transformation
The collector is configured to automatically concatenate the deployment environment to service names:
- Original: `ProducerApi` → Modified: `ProducerApi-development`
- Original: `ConsumerApi` → Modified: `ConsumerApi-development`

This is achieved using the **transform processor** in the OpenTelemetry collector configuration.

## 🏗️ Architecture

```mermaid
graph LR
    DB[(PostgreSQL)] --> Producer[Producer API]
    Producer -->|Timer/30s| Consumer[Consumer API]
    Producer --> OTel[OTel Collector + Transform]
    Consumer --> OTel
    OTel --> Aspire[Aspire Dashboard]
    OTel --> Debug[Debug Console]
    
    OTel --> |service.name-development| Output[Modified Telemetry]
```

### Components

1. **PostgreSQL Database**: Persistent storage with PgAdmin interface
2. **Producer API**: Reads from database and sends data on timer
3. **Consumer API**: Receives and caches data in memory
4. **OpenTelemetry Collector**: Collects, transforms, and exports telemetry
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

The Aspire dashboard will automatically open showing services with transformed names.

### Verification Scripts

```bash
# Verify collector configuration
pwsh.exe -ExecutionPolicy Bypass -File verify-collector-config.ps1

# Test service name transformation (requires running app)
pwsh.exe -ExecutionPolicy Bypass -File test-service-names.ps1
```

## 🔧 Collector Configuration

### Transform Processor Setup
The collector uses a transform processor to modify service names:

```yaml
processors:
  transform:
    error_mode: ignore
    trace_statements:
      - context: resource
        statements:
          - set(attributes["service.name"], Concat([attributes["service.name"], "-", attributes["deployment.environment"]], "")) where attributes["service.name"] != nil and attributes["deployment.environment"] != nil
```

### Full Pipeline
```yaml
service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [memory_limiter, resource, transform, batch]
      exporters: [debug, logging]
```

## 📊 Features

### OpenTelemetry Key Modification
- **Service Name Concatenation**: Automatic environment suffix addition
- **Resource Attribute Processing**: Deployment environment injection
- **Transform Pipeline**: Traces, metrics, and logs transformation
- **Verification Tools**: PowerShell scripts for validation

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

## 🛠️ Modifying Collector Behavior

### Adding New Transform Rules

Edit `OtelServiceConcat.AppHost/otel-collector-config.yaml`:

```yaml
processors:
  transform:
    trace_statements:
      - context: span
        statements:
          # Add custom attributes
          - set(attributes["custom.environment"], "production")
          # Modify existing attributes
          - replace_pattern(attributes["http.url"], "localhost", "example.com")
```

### Additional Processors
```yaml
processors:
  # Filter out health checks
  filter:
    traces:
      span:
        - attributes["http.url"] == "/health"
  
  # Add consistent attributes
  resource:
    attributes:
      - key: service.version
        value: "1.0.0"
        action: insert
```

## 📝 Testing

### Integration Tests
Run the test suite to verify service name transformation:

```bash
dotnet test OtelServiceConcat/OtelServiceConcat.Tests/
```

Key test cases:
- `ServiceNameConcatenation_WorksCorrectly`: Verifies telemetry generation
- `CollectorTransformProcessor_IsConfigured`: Validates collector setup

### Manual Verification
1. Start the application
2. Check Aspire dashboard for modified service names
3. Look for services named `[ServiceName]-development`
4. Review collector debug logs for transformation evidence

## 🔍 Monitoring

### Expected Service Names
- `ProducerApi-development`
- `ConsumerApi-development`
- `otel-collector` (unchanged)

### Verification Points
- **Aspire Dashboard**: Services tab shows modified names
- **Traces**: Service names in distributed traces are updated
- **Metrics**: Service dimension values include environment suffix
- **Logs**: Log entries show transformed service names

## 🐛 Troubleshooting

### Common Issues

1. **Transform Not Applied**:
   - Verify processor order in pipeline
   - Check deployment.environment attribute is set
   - Review collector logs for errors

2. **Service Names Unchanged**:
   - Confirm transform processor is in pipeline
   - Validate OTTL syntax in configuration
   - Ensure resource processor sets deployment.environment

3. **Collector Startup Failures**:
   - Run configuration verification script
   - Check YAML syntax and indentation
   - Review processor compatibility

## 📚 Resources

- [OpenTelemetry Transform Processor](https://github.com/open-telemetry/opentelemetry-collector-contrib/tree/main/processor/transformprocessor)
- [OTTL Functions Reference](https://github.com/open-telemetry/opentelemetry-collector-contrib/blob/main/pkg/ottl/README.md)
- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/)

## 📄 License

This project is for demonstration purposes. Modify and use as needed for your OpenTelemetry collector experiments.
