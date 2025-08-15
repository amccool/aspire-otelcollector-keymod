var builder = DistributedApplication.CreateBuilder(args);

// Add PostgreSQL database
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var appDb = postgres.AddDatabase("appdb");

// Add OpenTelemetry Collector with OTLP exporter
var otelCollector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib", "0.110.0")
    .WithHttpEndpoint(targetPort: 4318, name: "otlp-http")
    .WithEndpoint(targetPort: 4317, port: 4317, name: "otlp-grpc", scheme: "http")
    .WithHttpEndpoint(targetPort: 13133, name: "health-check")
    .WithHttpEndpoint(targetPort: 55679, name: "zpages")
    .WithBindMount("./otel-collector-config.yaml", "/etc/otelcol-contrib/config.yaml")
    .WithArgs("--config=/etc/otelcol-contrib/config.yaml");

// Add Producer API (reads from PostgreSQL)
var producerApi = builder.AddProject<Projects.ProducerApi>("producerapi")
    .WithReference(appDb)
    .WaitFor(postgres)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", "http://localhost:4317")
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "grpc")
    .WithEnvironment("OTEL_SERVICE_NAME", "producer-api")
    .WithEnvironment("OTEL_METRICS_EXPORTER", "otlp")
    .WithEnvironment("OTEL_TRACES_EXPORTER", "otlp")
    .WithEnvironment("OTEL_LOGS_EXPORTER", "otlp");

// Add Consumer API (receives and caches data)
var consumerApi = builder.AddProject<Projects.ConsumerApi>("consumerapi")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", "http://localhost:4317")
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "grpc")
    .WithEnvironment("OTEL_SERVICE_NAME", "consumer-api")
    .WithEnvironment("OTEL_METRICS_EXPORTER", "otlp")
    .WithEnvironment("OTEL_TRACES_EXPORTER", "otlp")
    .WithEnvironment("OTEL_LOGS_EXPORTER", "otlp");

// Producer API needs to know Consumer API endpoint
producerApi.WithReference(consumerApi);

builder.Build().Run();