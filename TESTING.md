# Testing Guide for OtelServiceConcat

This document provides comprehensive testing instructions for the OtelServiceConcat solution.

## 📋 Test Types

### 1. Unit Tests
Currently not implemented. Future implementation should cover:
- Business logic in services
- Data validation
- Cache operations
- Background service logic

### 2. Integration Tests
Located in `OtelServiceConcat.Tests/IntegrationTests/`

#### Running Integration Tests

```bash
# Run all tests
cd OtelServiceConcat
dotnet test

# Run with detailed output
dotnet test --logger "console;verbosity=detailed"

# Run specific test class
dotnet test --filter "FullyQualifiedName~ProducerApiTests"

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"
```

### 3. API Tests (Manual/Scripted)

Two test scripts are provided for API testing:

#### PowerShell Script (Windows)
```powershell
# Basic run
.\test-api.ps1

# Custom URLs
.\test-api.ps1 -ProducerUrl "https://localhost:7049" -ConsumerUrl "https://localhost:7062"

# Skip SSL certificate validation
.\test-api.ps1 -SkipSSLCheck
```

#### Bash Script (Linux/Mac)
```bash
# Make executable
chmod +x test-api.sh

# Basic run
./test-api.sh

# Custom URLs
PRODUCER_URL=https://localhost:7049 CONSUMER_URL=https://localhost:7062 ./test-api.sh
```

## 🧪 Test Coverage

### Producer API Tests
- ✅ Health check endpoint
- ✅ CRUD operations (Create, Read, Update, Delete)
- ✅ Get all items
- ✅ Get specific item by ID
- ✅ Swagger UI accessibility
- ✅ Invalid ID handling

### Consumer API Tests
- ✅ Health check endpoint
- ✅ Batch data reception
- ✅ Cache retrieval (all items)
- ✅ Cache retrieval (specific item)
- ✅ Cache statistics
- ✅ Cache clearing
- ✅ Empty batch handling
- ✅ Swagger UI accessibility

### Aspire Integration Tests
- ✅ Service health checks
- ✅ PostgreSQL connectivity
- ✅ Data flow from Producer to Consumer
- ✅ OpenTelemetry Collector status
- ✅ Cache statistics functionality

## 🔧 Manual Testing with curl

### Producer API

```bash
# Health check
curl -k https://localhost:7049/health

# Get all data
curl -k https://localhost:7049/api/data

# Create item
curl -k -X POST https://localhost:7049/api/data \
  -H "Content-Type: application/json" \
  -d '{"name":"Test","description":"Test item","value":99.9,"category":"Test","isActive":true}'

# Get specific item
curl -k https://localhost:7049/api/data/1

# Update item
curl -k -X PUT https://localhost:7049/api/data/1 \
  -H "Content-Type: application/json" \
  -d '{"id":1,"name":"Updated","description":"Updated item","value":199.9,"category":"Test","isActive":false}'

# Delete item
curl -k -X DELETE https://localhost:7049/api/data/1
```

### Consumer API

```bash
# Health check
curl -k https://localhost:7062/health

# Get cached data
curl -k https://localhost:7062/api/data

# Send batch
curl -k -X POST https://localhost:7062/api/data/batch \
  -H "Content-Type: application/json" \
  -d '[{"id":1,"name":"Item1","value":10.5,"category":"Test","isActive":true}]'

# Get cache statistics
curl -k https://localhost:7062/api/data/stats

# Get specific cached item
curl -k https://localhost:7062/api/data/1

# Clear cache
curl -k -X DELETE https://localhost:7062/api/data/clear
```

## 🔍 OpenTelemetry Testing

### Verify Telemetry Collection

1. **Check Collector Health:**
```bash
curl http://localhost:13133
```

2. **View ZPages (Debug Interface):**
```
http://localhost:55679/debug/tracez
http://localhost:55679/debug/pipelinez
```

3. **Aspire Dashboard:**
- Navigate to https://localhost:17029
- Check Traces tab for distributed traces
- Check Metrics tab for custom metrics
- Check Logs tab for structured logs

### Custom Telemetry Verification

Look for these custom telemetry items:

**Traces:**
- `TransferData` - Background service data transfer
- `GetAllData` - API endpoint traces
- `AddBatchToCache` - Cache operations
- `GetCacheStats` - Statistics operations

**Metrics:**
- `cache.items.added` - Items added to cache
- `cache.items.retrieved` - Items retrieved
- `cache.items.total` - Total cached items

## 📊 Performance Testing

### Load Testing with k6

Create a `load-test.js` file:

```javascript
import http from 'k6/http';
import { check } from 'k6';

export let options = {
  stages: [
    { duration: '30s', target: 20 },
    { duration: '1m', target: 20 },
    { duration: '30s', target: 0 },
  ],
};

export default function() {
  // Test Producer API
  let response = http.get('https://localhost:7049/api/data', {
    insecureSkipTLSVerify: true
  });
  check(response, {
    'status is 200': (r) => r.status === 200,
  });
  
  // Test Consumer API
  response = http.get('https://localhost:7062/api/data', {
    insecureSkipTLSVerify: true
  });
  check(response, {
    'status is 200': (r) => r.status === 200,
  });
}
```

Run with: `k6 run load-test.js`

## 🐛 Debugging Failed Tests

### Common Issues and Solutions

1. **Database Connection Issues**
   - Ensure PostgreSQL container is running: `docker ps`
   - Check connection string in Aspire dashboard
   - Verify database exists: `docker exec [container] psql -U postgres -l`

2. **Port Conflicts**
   - Check if ports are in use: `netstat -an | findstr :7049`
   - Modify ports in `launchSettings.json` if needed

3. **SSL Certificate Errors**
   - Use `-k` flag with curl
   - Use `-SkipSSLCheck` with PowerShell script
   - Trust dev certificates: `dotnet dev-certs https --trust`

4. **Data Transfer Not Working**
   - Verify items have `IsActive = true`
   - Check background service logs in Aspire dashboard
   - Ensure Consumer API is reachable from Producer

5. **Cache Not Persisting**
   - Remember cache has TTL (5 min sliding, 1 hour absolute)
   - Check memory limits aren't exceeded
   - Verify batch format is correct

## 📈 Test Metrics

Track these metrics for test quality:

- **Code Coverage**: Aim for >80%
- **Test Execution Time**: Keep under 5 minutes
- **Flaky Tests**: Identify and fix unreliable tests
- **API Response Times**: Monitor for performance regressions

## 🚀 CI/CD Integration

### GitHub Actions Example

```yaml
name: Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '9.0.x'
    
    - name: Restore dependencies
      run: dotnet restore OtelServiceConcat/OtelServiceConcat.slnx
    
    - name: Build
      run: dotnet build OtelServiceConcat/OtelServiceConcat.slnx --no-restore
    
    - name: Test
      run: dotnet test OtelServiceConcat/OtelServiceConcat.slnx --no-build --logger "trx;LogFileName=test-results.trx"
    
    - name: Upload test results
      uses: actions/upload-artifact@v3
      with:
        name: test-results
        path: '**/test-results.trx'
```

## 📝 Test Checklist

Before deploying, ensure:

- [ ] All integration tests pass
- [ ] API test scripts run successfully
- [ ] Data transfer between services works
- [ ] OpenTelemetry data is being collected
- [ ] Health checks return healthy
- [ ] Swagger UI is accessible
- [ ] Database migrations/initialization works
- [ ] Cache operations function correctly
- [ ] No memory leaks during extended runs
- [ ] Performance meets requirements