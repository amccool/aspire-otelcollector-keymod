# Test script to generate telemetry and verify service name concatenation
Write-Host "Waiting for services to be ready..."
Start-Sleep -Seconds 30

# Try to find the actual port for ProducerApi by checking running processes or using a common range
$producerPorts = @(7001, 7002, 7003, 5001, 5000, 8080, 8081)
$consumerPorts = @(7002, 7003, 7004, 5002, 5003, 8082, 8083)

$producerUrl = $null
$consumerUrl = $null

Write-Host "Checking for ProducerApi..."
foreach ($port in $producerPorts) {
    try {
        $response = Invoke-WebRequest -Uri "https://localhost:$port/health" -UseBasicParsing -TimeoutSec 2 -SkipCertificateCheck
        if ($response.StatusCode -eq 200) {
            $producerUrl = "https://localhost:$port"
            Write-Host "Found ProducerApi at $producerUrl"
            break
        }
    }
    catch {
        # Continue checking
    }
}

Write-Host "Checking for ConsumerApi..."
foreach ($port in $consumerPorts) {
    try {
        $response = Invoke-WebRequest -Uri "https://localhost:$port/health" -UseBasicParsing -TimeoutSec 2 -SkipCertificateCheck
        if ($response.StatusCode -eq 200) {
            $consumerUrl = "https://localhost:$port"
            Write-Host "Found ConsumerApi at $consumerUrl"
            break
        }
    }
    catch {
        # Continue checking
    }
}

if ($producerUrl) {
    Write-Host "Testing ProducerApi at $producerUrl"
    try {
        # Create test data
        $testData = @{
            Name = "ServiceNameTest"
            Description = "Testing service name concatenation"
            Value = 123.45
            Category = "Test"
            IsActive = $true
        } | ConvertTo-Json

        $response = Invoke-WebRequest -Uri "$producerUrl/api/data" -Method POST -Body $testData -ContentType "application/json" -UseBasicParsing -SkipCertificateCheck
        Write-Host "ProducerApi POST response: $($response.StatusCode)"
        
        # Get data to generate more telemetry
        $response = Invoke-WebRequest -Uri "$producerUrl/api/data" -UseBasicParsing -SkipCertificateCheck
        Write-Host "ProducerApi GET response: $($response.StatusCode)"
    }
    catch {
        Write-Host "Error testing ProducerApi: $($_.Exception.Message)"
    }
}

if ($consumerUrl) {
    Write-Host "Testing ConsumerApi at $consumerUrl"
    try {
        $response = Invoke-WebRequest -Uri "$consumerUrl/api/data/stats" -UseBasicParsing -SkipCertificateCheck
        Write-Host "ConsumerApi stats response: $($response.StatusCode)"
    }
    catch {
        Write-Host "Error testing ConsumerApi: $($_.Exception.Message)"
    }
}

Write-Host "Telemetry generation completed. Check collector logs for service names ending with '-development'"