# OpenTelemetry Data Modification Guide

This document explains how to modify, transform, and process OpenTelemetry data in this solution.

## 📊 Current OpenTelemetry Setup

### Data Sources
1. **ProducerApi**: Custom activities for data operations
2. **ConsumerApi**: Custom metrics for cache operations
3. **ASP.NET Core**: Automatic HTTP instrumentation
4. **Entity Framework Core**: Database query traces
5. **HTTP Client**: Outbound request traces

### Current Pipeline
```
Services → OTLP → Collector → Processors → Exporters → Destinations
```

## 🔧 Modifying OpenTelemetry Data

### 1. Collector-Level Modifications

Edit `OtelServiceConcat.AppHost/otel-collector-config.yaml`:

#### Add Attribute Processor
```yaml
processors:
  attributes/custom:
    actions:
      - key: environment
        value: production
        action: insert
      - key: sensitive_data
        action: delete
      - key: user_id
        action: hash
```

#### Add Transform Processor
```yaml
processors:
  transform/metrics:
    metric_statements:
      - context: datapoint
        statements:
          - set(attributes["team"], "platform")
          - set(attributes["region"], "us-west")
    
  transform/traces:
    trace_statements:
      - context: span
        statements:
          - set(name, Concat([name, "_modified"], ""))
          - set(attributes["custom"], "value")
```

#### Add Filter Processor
```yaml
processors:
  filter/traces:
    traces:
      span:
        - 'attributes["http.method"] == "OPTIONS"'
        - 'name == "HealthCheck"'
  
  filter/metrics:
    metrics:
      metric:
        - 'name == "system.cpu.time"'
```

#### Add Batch Processor with Custom Settings
```yaml
processors:
  batch/custom:
    send_batch_size: 10000
    timeout: 10s
    send_batch_max_size: 11000
```

#### Add Sampling Processor
```yaml
processors:
  probabilistic_sampler:
    sampling_percentage: 10  # Sample 10% of traces
  
  tail_sampling:
    policies:
      - name: errors-policy
        type: status_code
        status_code: 
          status_codes: [ERROR]
      - name: slow-traces
        type: latency
        latency:
          threshold_ms: 1000
```

### 2. Service-Level Modifications

#### Custom Activity Enrichment (ProducerApi)
```csharp
// In ProducerApi/Services/DataTransferService.cs
public class EnrichedDataTransferService : BackgroundService
{
    private readonly ActivitySource _activitySource;
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var activity = _activitySource.StartActivity("TransferData");
        
        // Add custom attributes
        activity?.SetTag("deployment.environment", "production");
        activity?.SetTag("service.version", "1.0.0");
        activity?.SetTag("transfer.priority", "high");
        
        // Add custom events
        activity?.AddEvent(new ActivityEvent("TransferStarted", 
            default, 
            new ActivityTagsCollection 
            { 
                ["timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() 
            }));
        
        // Add baggage for context propagation
        activity?.SetBaggage("correlation.id", Guid.NewGuid().ToString());
    }
}
```

#### Custom Metrics with Dimensions (ConsumerApi)
```csharp
// In ConsumerApi/Services/DataCacheService.cs
public class EnhancedDataCacheService
{
    private readonly Meter _meter;
    private readonly Histogram<double> _cacheLatency;
    private readonly UpDownCounter<int> _cacheSize;
    
    public EnhancedDataCacheService()
    {
        _meter = new Meter("ConsumerApi.Cache", "1.0.0");
        
        _cacheLatency = _meter.CreateHistogram<double>(
            "cache.operation.duration",
            unit: "ms",
            description: "Cache operation latency");
            
        _cacheSize = _meter.CreateUpDownCounter<int>(
            "cache.size.bytes",
            unit: "By",
            description: "Current cache size in bytes");
    }
    
    public void RecordOperation(string operation, double duration, bool success)
    {
        _cacheLatency.Record(duration, 
            new KeyValuePair<string, object?>("operation", operation),
            new KeyValuePair<string, object?>("success", success),
            new KeyValuePair<string, object?>("cache_type", "memory"));
    }
}
```

### 3. Advanced Collector Configurations

#### Concatenation Processor (Custom)
```yaml
processors:
  groupbytrace:
    wait_duration: 10s
    num_traces: 1000
    
  spanmetrics:
    metrics_exporter: otlphttp/metrics
    dimensions:
      - name: http.method
      - name: http.status_code
```

#### Resource Detection
```yaml
processors:
  resource:
    attributes:
      - key: service.instance.id
        from_attribute: host.name
        action: insert
      - key: deployment.environment
        value: ${DEPLOYMENT_ENV}
        action: upsert
```

#### Routing Based on Attributes
```yaml
exporters:
  routing:
    from_attribute: team
    table:
      - value: platform
        exporters: [otlphttp/platform]
      - value: application
        exporters: [otlphttp/application]
    default_exporters: [otlphttp/default]
```

### 4. Custom Exporter Configurations

#### Export to Multiple Destinations
```yaml
exporters:
  # Prometheus for metrics
  prometheus:
    endpoint: "0.0.0.0:8889"
    
  # Jaeger for traces
  jaeger:
    endpoint: jaeger-collector:14250
    tls:
      insecure: true
      
  # Elasticsearch for logs
  elasticsearch:
    endpoints: [https://elasticsearch:9200]
    logs_index: otel-logs
    
  # Custom HTTP endpoint
  otlphttp/custom:
    endpoint: https://my-backend.com/v1/traces
    headers:
      api-key: ${API_KEY}
```

### 5. Implementing Custom Processing Logic

#### Create Custom Processor Extension
```csharp
// In a new project: OtelServiceConcat.Processors
public class DataConcatenationProcessor : IProcessor
{
    public void ProcessTraces(IEnumerable<Span> spans)
    {
        var concatenated = new StringBuilder();
        foreach (var span in spans)
        {
            // Concatenate span names
            concatenated.Append(span.Name).Append("|");
            
            // Modify span attributes
            span.Attributes["concatenated"] = true;
            span.Attributes["processed_at"] = DateTime.UtcNow;
        }
        
        // Create new synthetic span
        CreateSyntheticSpan("ConcatenatedOperation", concatenated.ToString());
    }
    
    public void ProcessMetrics(IEnumerable<Metric> metrics)
    {
        // Aggregate metrics
        var aggregated = metrics
            .GroupBy(m => m.Name)
            .Select(g => new AggregatedMetric
            {
                Name = g.Key + "_aggregated",
                Value = g.Sum(m => m.Value),
                Timestamp = DateTime.UtcNow
            });
    }
}
```

## 📝 Complete Example: Data Concatenation Pipeline

### Step 1: Update Collector Config
```yaml
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317

processors:
  # Batch spans for concatenation
  batch:
    timeout: 5s
    send_batch_size: 100
    
  # Group by trace for correlation
  groupbytrace:
    wait_duration: 10s
    
  # Transform and concatenate
  transform/concatenate:
    trace_statements:
      - context: span
        statements:
          - set(attributes["concatenated"], true)
          - set(attributes["batch_id"], UUID())
          
  # Add metadata
  attributes/metadata:
    actions:
      - key: pipeline.version
        value: "1.0.0"
        action: insert
      - key: processor.name
        value: "concatenation"
        action: insert

exporters:
  # Export concatenated data
  otlphttp/concatenated:
    endpoint: http://concatenation-service:4318
    
  # Also keep raw data
  otlphttp/raw:
    endpoint: http://raw-storage:4318

service:
  pipelines:
    traces/concatenated:
      receivers: [otlp]
      processors: [batch, groupbytrace, transform/concatenate, attributes/metadata]
      exporters: [otlphttp/concatenated]
    
    traces/raw:
      receivers: [otlp]
      processors: [batch]
      exporters: [otlphttp/raw]
```

### Step 2: Implement Service-Side Processing
```csharp
// Add to ProducerApi or create new service
public class TelemetryProcessingService : BackgroundService
{
    private readonly ILogger<TelemetryProcessingService> _logger;
    private readonly ActivitySource _activitySource;
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Create parent span for concatenation
            using var activity = _activitySource.StartActivity(
                "ConcatenateData", 
                ActivityKind.Internal);
            
            // Add concatenation metadata
            activity?.SetTag("concatenation.timestamp", DateTime.UtcNow);
            activity?.SetTag("concatenation.version", "1.0");
            
            // Process and concatenate data
            var concatenatedData = await ProcessDataAsync();
            
            // Record result
            activity?.SetTag("concatenation.result.size", concatenatedData.Length);
            activity?.SetTag("concatenation.result.checksum", GetChecksum(concatenatedData));
            
            // Emit custom metric
            RecordConcatenationMetric(concatenatedData);
            
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
```

## 🎯 Use Cases for Modifications

### 1. Data Reduction
- Sample high-volume traces
- Aggregate metrics before export
- Filter out unnecessary attributes

### 2. Data Enrichment
- Add deployment information
- Include business context
- Inject correlation IDs

### 3. Compliance
- Remove PII data
- Hash sensitive fields
- Filter by geography

### 4. Performance Optimization
- Batch similar operations
- Compress large payloads
- Route to appropriate backends

### 5. Business Logic
- Calculate custom metrics
- Create synthetic transactions
- Alert on patterns

## 🔍 Testing Modifications

### Local Testing
```bash
# Run with custom collector config
docker run -v ./custom-config.yaml:/etc/otel/config.yaml \
  otel/opentelemetry-collector-contrib:latest \
  --config=/etc/otel/config.yaml

# Verify processing
curl http://localhost:13133/health
curl http://localhost:55679/debug/tracez
```

### Validation Steps
1. Check Aspire dashboard for modified data
2. Review collector logs for processing errors
3. Verify metrics in Prometheus/Grafana
4. Trace flow in Jaeger/Zipkin

## 📚 Additional Resources

- [OTel Collector Processors](https://github.com/open-telemetry/opentelemetry-collector-contrib/tree/main/processor)
- [OTel Transformation Language](https://github.com/open-telemetry/opentelemetry-collector-contrib/tree/main/pkg/ottl)
- [Custom Collector Development](https://opentelemetry.io/docs/collector/custom-collector/)
- [OTel .NET SDK](https://github.com/open-telemetry/opentelemetry-dotnet)