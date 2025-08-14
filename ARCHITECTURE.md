# Architecture Documentation - OtelServiceConcat

## 🎯 Project Purpose

OtelServiceConcat is a demonstration project showcasing OpenTelemetry (OTel) data collection, processing, and modification capabilities in a microservices architecture. The project implements a data pipeline where telemetry can be captured, transformed, and analyzed at multiple points.

## 🏗️ System Architecture

### High-Level Overview

```
┌─────────────────┐     Timer/30s      ┌─────────────────┐
│                 │────────────────────>│                 │
│  Producer API   │                     │  Consumer API   │
│   (Port 7049)   │                     │   (Port 7062)   │
│                 │                     │                 │
└────────┬────────┘                     └────────┬────────┘
         │                                       │
         │ Read/Write                            │ Cache Ops
         ▼                                       ▼
┌─────────────────┐                     ┌─────────────────┐
│   PostgreSQL    │                     │  Memory Cache   │
│    Database     │                     │   (In-Memory)   │
└─────────────────┘                     └─────────────────┘
         
         │                                       │
         └──────────────┬────────────────────────┘
                        │
                  OTLP (gRPC/HTTP)
                        │
                        ▼
              ┌─────────────────┐
              │  OTel Collector  │
              │   (Port 4317)    │
              └────────┬─────────┘
                       │
            ┌──────────┴──────────┐
            ▼                     ▼
    ┌──────────────┐      ┌──────────────┐
    │    Aspire    │      │    Debug     │
    │   Dashboard  │      │   Console    │
    └──────────────┘      └──────────────┘
```

### Component Responsibilities

#### 1. Producer API (ProducerApi)
**Purpose**: Data source and originator
- Manages CRUD operations for data items
- Connects to PostgreSQL for persistence
- Runs background service for scheduled data transfer
- Generates telemetry for all database operations

**Key Technologies**:
- ASP.NET Core 9.0
- Entity Framework Core
- PostgreSQL driver (Npgsql)
- Background services (IHostedService)

#### 2. Consumer API (ConsumerApi)
**Purpose**: Data receiver and cache manager
- Receives data batches from Producer
- Maintains in-memory cache with TTL
- Provides cache statistics and management
- Generates metrics for cache operations

**Key Technologies**:
- ASP.NET Core 9.0
- IMemoryCache
- Custom metrics with System.Diagnostics.Metrics

#### 3. PostgreSQL Database
**Purpose**: Persistent data storage
- Stores DataItems table
- Managed by Entity Framework Core
- Containerized via Docker
- Includes PgAdmin for management

#### 4. OpenTelemetry Collector
**Purpose**: Telemetry pipeline
- Receives traces, metrics, and logs via OTLP
- Processes telemetry with configurable processors
- Exports to multiple destinations
- Provides health and debug endpoints

**Configuration Points**:
- Receivers: OTLP (gRPC/HTTP)
- Processors: Batch, Memory Limiter, Transform
- Exporters: Aspire Dashboard, Debug Console

#### 5. Aspire Host (AppHost)
**Purpose**: Orchestration and service discovery
- Manages container lifecycle
- Configures service dependencies
- Sets up networking and service discovery
- Manages environment variables

## 📊 Data Flow

### 1. Normal Operation Flow
```
1. User/System creates data via Producer API
2. Data is persisted to PostgreSQL
3. Background service queries active items every 30 seconds
4. Active items are serialized and sent to Consumer API
5. Consumer API caches received data with TTL
6. Cached data is available via Consumer API endpoints
```

### 2. Telemetry Flow
```
1. Services generate spans, metrics, and logs
2. OpenTelemetry SDK batches telemetry
3. Telemetry is exported via OTLP to Collector
4. Collector processes telemetry (batch, transform)
5. Processed telemetry is exported to:
   - Aspire Dashboard for visualization
   - Debug console for development
   - (Future: Other backends like Jaeger, Prometheus)
```

## 🔍 OpenTelemetry Implementation

### Instrumentation Sources

#### Automatic Instrumentation
- **ASP.NET Core**: HTTP requests, middleware
- **HTTP Client**: Outbound HTTP calls
- **Entity Framework Core**: Database queries
- **Runtime**: GC, threads, memory metrics

#### Custom Instrumentation

**Activity Sources (Traces)**:
- `ProducerApi.DataTransfer` - Background transfer operations
- `ProducerApi.DataController` - CRUD operations
- `ConsumerApi.DataCache` - Cache operations
- `ConsumerApi.DataController` - API operations

**Meters (Metrics)**:
- `ConsumerApi.Metrics` - Cache metrics
  - `cache.items.added` - Counter
  - `cache.items.retrieved` - Counter
  - `cache.items.total` - Observable gauge

### Telemetry Attributes

Standard attributes added to all telemetry:
- `service.name` - Service identifier
- `deployment.environment` - Environment (dev/prod)
- `service.version` - Application version
- `service.instance.id` - Instance identifier

Custom attributes per operation:
- `data.id` - Data item identifier
- `batch.size` - Batch operation size
- `cache.hit` - Cache hit/miss indicator
- `transfer.status` - Transfer operation result

## 🔧 Configuration Management

### Service Configuration

#### Connection Strings
Managed by Aspire service discovery:
- `appdb` - PostgreSQL connection
- `consumerapi` - Consumer API endpoint

#### Environment Variables
Set by AppHost for each service:
```
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317
OTEL_EXPORTER_OTLP_PROTOCOL=grpc
OTEL_SERVICE_NAME=[service-specific]
OTEL_METRICS_EXPORTER=otlp
OTEL_TRACES_EXPORTER=otlp
OTEL_LOGS_EXPORTER=otlp
```

### Collector Configuration

Located in `otel-collector-config.yaml`:
- **Receivers**: Protocol and port configuration
- **Processors**: Data transformation pipeline
- **Exporters**: Destination configuration
- **Service Pipelines**: Routing configuration

## 🔐 Security Considerations

### Current Implementation
- HTTPS enabled for all APIs
- Development certificates for local testing
- No authentication/authorization (demo purposes)
- Database uses container-generated passwords

### Production Recommendations
1. Implement JWT/OAuth authentication
2. Add API rate limiting
3. Enable TLS for all communications
4. Use Azure Key Vault or similar for secrets
5. Implement proper RBAC
6. Add input validation and sanitization
7. Enable audit logging

## 🚀 Deployment Patterns

### Local Development
- Docker Desktop for containers
- .NET Aspire for orchestration
- Local PostgreSQL instance
- Development certificates

### Container Deployment
```yaml
services:
  postgres:
    image: postgres:latest
    environment:
      POSTGRES_PASSWORD: ${DB_PASSWORD}
  
  producer-api:
    build: ./ProducerApi
    depends_on:
      - postgres
      - otel-collector
  
  consumer-api:
    build: ./ConsumerApi
    depends_on:
      - otel-collector
  
  otel-collector:
    image: otel/opentelemetry-collector-contrib
    volumes:
      - ./otel-config.yaml:/etc/otel/config.yaml
```

### Kubernetes Deployment
- Use Helm charts for service deployment
- ConfigMaps for OTel Collector configuration
- Secrets for sensitive data
- Horizontal Pod Autoscaling for APIs
- PersistentVolumeClaims for PostgreSQL

## 📈 Scalability Considerations

### Current Limitations
- In-memory cache (not distributed)
- Single PostgreSQL instance
- Fixed 30-second transfer interval
- No message queue for reliability

### Scaling Strategies

#### Horizontal Scaling
- Producer API: Stateless, can scale horizontally
- Consumer API: Requires distributed cache (Redis)
- OTel Collector: Can run multiple instances

#### Vertical Scaling
- Increase memory for cache-heavy workloads
- Increase CPU for high-throughput scenarios

#### Data Scaling
- Implement database sharding
- Add read replicas for Producer API
- Implement cache partitioning

## 🔄 Resilience Patterns

### Current Implementation
- HTTP resilience via Polly (retry, circuit breaker)
- Service discovery for dynamic endpoints
- Health checks for all services

### Recommended Additions
1. **Message Queue**: Add RabbitMQ/Kafka for reliable data transfer
2. **Distributed Cache**: Replace in-memory with Redis
3. **Circuit Breaker**: Prevent cascade failures
4. **Bulkhead**: Isolate critical resources
5. **Timeout**: Prevent hanging operations
6. **Retry with Backoff**: Handle transient failures

## 🎯 Use Cases for OTel Modifications

### 1. Data Enrichment
Add business context to telemetry:
- Customer ID correlation
- Business transaction tracking
- Cost allocation tags

### 2. Data Reduction
Reduce telemetry volume:
- Sampling strategies
- Aggregation before export
- Filtering unnecessary attributes

### 3. Compliance
Meet regulatory requirements:
- PII removal/hashing
- Geographic filtering
- Data retention policies

### 4. Performance Optimization
Improve system performance:
- Batch similar operations
- Compress large payloads
- Route to appropriate backends

### 5. Custom Analytics
Business-specific processing:
- Calculate custom KPIs
- Detect anomalies
- Generate alerts

## 🧩 Extension Points

### Adding New Services
1. Create new ASP.NET Core project
2. Add reference to ServiceDefaults
3. Register in AppHost
4. Configure service dependencies
5. Add custom telemetry

### Adding New Telemetry
1. Create ActivitySource for traces
2. Create Meter for metrics
3. Register in ServiceDefaults
4. Add to Collector configuration

### Adding New Processors
1. Update `otel-collector-config.yaml`
2. Add processor configuration
3. Update pipeline configuration
4. Test with sample data

## 📝 Development Workflow

### Local Development
1. Start Aspire host: `dotnet run`
2. Access dashboard: https://localhost:17029
3. Test APIs via Swagger UI
4. Monitor telemetry in dashboard

### Testing
1. Run integration tests: `dotnet test`
2. Execute API tests: `./test-api.ps1`
3. Verify telemetry collection
4. Check performance metrics

### Debugging
1. Use Aspire dashboard for distributed tracing
2. Check collector debug output
3. Review service logs
4. Use PgAdmin for database inspection

## 🔗 Related Technologies

- **OpenTelemetry**: Observability framework
- **.NET Aspire**: Cloud-native app platform
- **Entity Framework Core**: ORM for .NET
- **PostgreSQL**: Relational database
- **Docker**: Containerization platform
- **Swagger/OpenAPI**: API documentation

## 📚 Further Reading

- [OpenTelemetry Documentation](https://opentelemetry.io/docs/)
- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [Entity Framework Core Guide](https://docs.microsoft.com/en-us/ef/core/)
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [Docker Best Practices](https://docs.docker.com/develop/dev-best-practices/)