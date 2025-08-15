# Script to verify OpenTelemetry collector configuration
Write-Host "Verifying OpenTelemetry Collector Configuration..."

$configPath = "OtelServiceConcat\OtelServiceConcat.AppHost\otel-collector-config.yaml"

if (Test-Path $configPath) {
    Write-Host "✓ Configuration file exists at: $configPath"
    
    $content = Get-Content $configPath -Raw
    
    # Check if transform processor is configured
    if ($content -match "transform:") {
        Write-Host "✓ Transform processor is configured"
    } else {
        Write-Host "✗ Transform processor is NOT configured"
        exit 1
    }
    
    # Check if the transform includes service.name concatenation
    if ($content -match 'set\(attributes\["service\.name"\].*Concat.*deployment\.environment') {
        Write-Host "✓ Service name concatenation is configured in transform processor"
    } else {
        Write-Host "✗ Service name concatenation is NOT properly configured"
        exit 1
    }
    
    # Check if transform is included in pipelines
    if ($content -match "processors:.*transform.*batch") {
        Write-Host "✓ Transform processor is included in processing pipelines"
    } else {
        Write-Host "✗ Transform processor is NOT included in processing pipelines"
        exit 1
    }
    
    # Check if deployment.environment is set
    if ($content -match "deployment\.environment" -and $content -match "value: development") {
        Write-Host "✓ Deployment environment is set to 'development'"
    } else {
        Write-Host "✗ Deployment environment is NOT properly configured"
        exit 1
    }
    
    Write-Host ""
    Write-Host "Configuration validation summary:"
    Write-Host "- Transform processor: Configured ✓"
    Write-Host "- Service name concatenation: Configured ✓"
    Write-Host "- Deployment environment: Set to 'development' ✓"
    Write-Host "- Pipeline integration: Configured ✓"
    Write-Host ""
    Write-Host "Expected result: Service names will be transformed from 'ServiceName' to 'ServiceName-development'"
    Write-Host "Configuration is valid and ready for testing!"
    
} else {
    Write-Host "✗ Configuration file not found at: $configPath"
    exit 1
}