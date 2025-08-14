# Troubleshooting Guide - OtelServiceConcat

## 🔴 Common Issues and Solutions

### 1. Application Won't Start

#### Issue: "Port already in use"
```
System.IO.IOException: Failed to bind to address http://localhost:7049: address already in use.
```

**Solution:**
```bash
# Windows - Find and kill process
netstat -ano | findstr :7049
taskkill /PID [process-id] /F

# Linux/Mac
lsof -i :7049
kill -9 [process-id]

# Or change port in launchSettings.json
```

#### Issue: "Docker not running"
```
Docker.DotNet.DockerApiException: Docker daemon is not running
```

**Solution:**
1. Start Docker Desktop
2. Wait for Docker to fully initialize
3. Verify: `docker ps`

#### Issue: ".NET SDK not found"
```
Could not execute because the application was not found or a compatible .NET SDK is not installed
```

**Solution:**
```bash
# Check installed SDKs
dotnet --list-sdks

# Install .NET 9.0 SDK
# Windows: Download from https://dot.net
# Linux: sudo apt-get install dotnet-sdk-9.0
# Mac: brew install dotnet-sdk
```

### 2. Database Issues

#### Issue: "relation 'DataItems' does not exist"
```
Npgsql.PostgresException (0x80004005): 42P01: relation "DataItems" does not exist
```

**Solution:**
```bash
# Option 1: Let EF Core create the database
# The application should do this automatically on startup

# Option 2: Manually create
cd OtelServiceConcat/ProducerApi
dotnet ef database update

# Option 3: Reset database
docker exec [postgres-container] psql -U postgres -c "DROP DATABASE IF EXISTS appdb; CREATE DATABASE appdb;"
```

#### Issue: "Password authentication failed"
```
Npgsql.PostgresException: 28P01: password authentication failed for user "postgres"
```

**Solution:**
```bash
# Check the password in Docker container
docker exec [postgres-container] printenv POSTGRES_PASSWORD

# Update connection string in appsettings.json or
# Let Aspire manage it automatically
```

#### Issue: "Database connection timeout"
```
System.TimeoutException: The operation has timed out
```

**Solution:**
1. Check PostgreSQL container is running: `docker ps`
2. Check network connectivity
3. Increase timeout in connection string:
```json
"ConnectionStrings": {
  "appdb": "Host=localhost;Database=appdb;Username=postgres;Password=password;Timeout=30;Command Timeout=30"
}
```

### 3. Service Communication Issues

#### Issue: "No data transferred between services"
**Symptoms:** Producer creates data but Consumer never receives it

**Solution:**
1. Verify items are active:
```bash
curl -k https://localhost:7049/api/data
# Check that items have "isActive": true
```

2. Check background service logs in Aspire dashboard

3. Verify Consumer API is accessible:
```bash
curl -k https://localhost:7062/health
```

4. Check service references in AppHost:
```csharp
producerApi.WithReference(consumerApi);
```

#### Issue: "HTTP 404 on API endpoints"
```
404 Not Found
```

**Solution:**
1. Check route configuration:
```csharp
[HttpGet("{id:int}")] // Note the :int constraint
```

2. Verify controller registration:
```csharp
builder.Services.AddControllers();
app.MapControllers();
```

3. Check Swagger UI for available endpoints

### 4. OpenTelemetry Issues

#### Issue: "No telemetry data in dashboard"
**Symptoms:** Aspire dashboard shows no traces/metrics

**Solution:**
1. Verify environment variables:
```bash
# In the service container
printenv | grep OTEL
```

2. Check collector is running:
```bash
docker ps | grep otel-collector
curl http://localhost:13133/health
```

3. Verify ActivitySource registration:
```csharp
// In ServiceDefaults/Extensions.cs
.WithTracing(tracing =>
{
    tracing.AddSource("YourActivitySourceName");
})
```

4. Check collector configuration:
```yaml
# Ensure pipelines are configured
service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [batch]
      exporters: [debug, otlphttp/aspire]
```

#### Issue: "Collector unhealthy"
```
Error: collector is not healthy
```

**Solution:**
1. Check collector logs:
```bash
docker logs [otel-collector-container]
```

2. Verify config file is mounted:
```bash
docker exec [otel-collector-container] ls /etc/otelcol-contrib/
```

3. Validate YAML configuration:
```bash
# Use online YAML validator or
yamllint otel-collector-config.yaml
```

### 5. API Testing Issues

#### Issue: "SSL certificate error"
```
curl: (60) SSL certificate problem: unable to get local issuer certificate
```

**Solution:**
```bash
# Option 1: Skip SSL verification
curl -k https://localhost:7049/api/data

# Option 2: Trust dev certificates
dotnet dev-certs https --trust

# Option 3: For PowerShell
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
```

#### Issue: "Connection refused"
```
curl: (7) Failed to connect to localhost port 7049: Connection refused
```

**Solution:**
1. Verify service is running
2. Check correct port number
3. Try HTTP instead of HTTPS
4. Check firewall settings

### 6. Build and Compilation Issues

#### Issue: "Package version conflict"
```
NU1605: Detected package downgrade
```

**Solution:**
```bash
# Clear NuGet cache
dotnet nuget locals all --clear

# Update packages
dotnet restore --force

# Or specify exact versions in .csproj
```

#### Issue: "Missing project reference"
```
error CS0234: The type or namespace name does not exist
```

**Solution:**
```bash
# Add missing reference
dotnet add reference ../ProjectName/ProjectName.csproj

# Or check .csproj file for correct paths
```

### 7. Performance Issues

#### Issue: "High memory usage"
**Symptoms:** Services consuming excessive memory

**Solution:**
1. Implement cache size limits:
```csharp
services.AddMemoryCache(options =>
{
    options.SizeLimit = 1024; // Number of entries
});
```

2. Add memory limits to containers:
```yaml
# In docker-compose.yml
services:
  producer-api:
    mem_limit: 512m
```

3. Use memory profiler to identify leaks

#### Issue: "Slow API responses"
**Symptoms:** API calls taking > 5 seconds

**Solution:**
1. Add database indexes:
```csharp
modelBuilder.Entity<DataItem>()
    .HasIndex(e => e.Category);
```

2. Implement pagination:
```csharp
public async Task<IActionResult> GetAll(int page = 1, int size = 50)
{
    var items = await _context.DataItems
        .Skip((page - 1) * size)
        .Take(size)
        .ToListAsync();
}
```

3. Use caching for frequently accessed data

### 8. Docker Issues

#### Issue: "Container keeps restarting"
```
STATUS: Restarting (1) 5 seconds ago
```

**Solution:**
1. Check container logs:
```bash
docker logs [container-name]
```

2. Check exit code:
```bash
docker inspect [container-name] --format='{{.State.ExitCode}}'
```

3. Verify Dockerfile and entrypoint

#### Issue: "Volume mount issues on Windows"
```
Error: cannot mount volume
```

**Solution:**
1. Enable file sharing in Docker Desktop settings
2. Use Windows-style paths in docker-compose
3. Check permissions on mounted directories

## 🛠️ Diagnostic Commands

### Health Checks
```bash
# Check all services
curl -k https://localhost:7049/health
curl -k https://localhost:7062/health
curl http://localhost:13133/health

# Check database
docker exec [postgres-container] pg_isready
```

### Logs
```bash
# View Aspire logs
dotnet run --verbosity detailed

# View container logs
docker logs [container-name] --tail 50 -f

# View Windows Event Log (for crashes)
Get-EventLog -LogName Application -Source ".NET Runtime" -Newest 10
```

### Network Diagnostics
```bash
# Test connectivity
ping localhost
telnet localhost 7049
nc -zv localhost 7049

# Check DNS resolution
nslookup consumerapi
```

### Process Diagnostics
```bash
# Windows
tasklist | findstr "ProducerApi ConsumerApi"
Get-Process | Where-Object {$_.Name -like "*Api*"}

# Linux/Mac
ps aux | grep -E "ProducerApi|ConsumerApi"
```

## 📞 Getting Help

### Before Asking for Help
1. Check this troubleshooting guide
2. Review logs in Aspire dashboard
3. Search existing GitHub issues
4. Try with a fresh clone of the repository

### Information to Provide
- Operating system and version
- .NET SDK version: `dotnet --version`
- Docker version: `docker --version`
- Full error message and stack trace
- Steps to reproduce the issue
- Relevant configuration files

### Where to Get Help
- GitHub Issues: [Create an issue with details]
- Stack Overflow: Tag with `aspire`, `opentelemetry`, `dotnet`
- Microsoft Q&A: .NET and Aspire questions
- OpenTelemetry Slack: #otel-dotnet channel

## 🔄 Reset Everything

If all else fails, complete reset:

```bash
# Stop all containers
docker stop $(docker ps -aq)
docker rm $(docker ps -aq)

# Clean Docker resources
docker system prune -a --volumes

# Clean .NET artifacts
git clean -xfd
dotnet nuget locals all --clear

# Reinstall packages
dotnet restore

# Rebuild
dotnet build --no-restore

# Start fresh
cd OtelServiceConcat/OtelServiceConcat.AppHost
dotnet run
```

## 📝 Logging for Debugging

### Enable Detailed Logging
```json
// appsettings.Development.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore": "Debug",
      "Microsoft.AspNetCore": "Debug",
      "System.Net.Http": "Debug"
    }
  }
}
```

### Add Custom Logging
```csharp
public class DataTransferService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Transfer service starting");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogDebug("Starting transfer cycle");
                await TransferData();
                _logger.LogDebug("Transfer cycle completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transfer failed");
            }
            
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
```