# PowerShell Test Script for OtelServiceConcat APIs
# Run this script after starting the Aspire application

param(
    [string]$ProducerUrl = "https://localhost:7049",
    [string]$ConsumerUrl = "https://localhost:7062",
    [switch]$SkipSSLCheck
)

# Colors for output
$successColor = "Green"
$errorColor = "Red"
$infoColor = "Yellow"
$normalColor = "White"

function Write-TestHeader {
    param([string]$TestName)
    Write-Host "`n========================================" -ForegroundColor $infoColor
    Write-Host " $TestName" -ForegroundColor $infoColor
    Write-Host "========================================" -ForegroundColor $infoColor
}

function Write-TestResult {
    param(
        [string]$TestName,
        [bool]$Success,
        [string]$Details = ""
    )
    
    if ($Success) {
        Write-Host "[PASS] $TestName" -ForegroundColor $successColor
    } else {
        Write-Host "[FAIL] $TestName" -ForegroundColor $errorColor
    }
    
    if ($Details) {
        Write-Host "       $Details" -ForegroundColor $normalColor
    }
}

# Skip SSL certificate validation if requested
if ($SkipSSLCheck) {
    Write-Host "Skipping SSL certificate validation..." -ForegroundColor $infoColor
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
}

# Test results tracking
$testsPassed = 0
$testsFailed = 0

# ============================================
# PRODUCER API TESTS
# ============================================

Write-TestHeader "PRODUCER API TESTS"

# Test 1: Health Check
Write-Host "`nTest 1: Producer API Health Check" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ProducerUrl/health" -Method Get -SkipCertificateCheck
    Write-TestResult -TestName "Producer Health Check" -Success $true -Details "Response: $response"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Producer Health Check" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 2: Get All Data (Initially might be empty)
Write-Host "`nTest 2: Get All Data Items" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ProducerUrl/api/data" -Method Get -SkipCertificateCheck
    $count = $response.Count
    Write-TestResult -TestName "Get All Data" -Success $true -Details "Found $count items"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Get All Data" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 3: Create New Data Item
Write-Host "`nTest 3: Create New Data Item" -ForegroundColor $normalColor
$newItem = @{
    name = "Test Sensor $(Get-Random -Maximum 1000)"
    description = "Created by PowerShell test script"
    value = Get-Random -Minimum 10.0 -Maximum 100.0
    category = "Test"
    isActive = $true
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri "$ProducerUrl/api/data" -Method Post `
        -Body $newItem -ContentType "application/json" -SkipCertificateCheck
    
    $global:createdItemId = $response.id
    Write-TestResult -TestName "Create Data Item" -Success $true `
        -Details "Created item with ID: $($response.id), Name: $($response.name)"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Create Data Item" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 4: Get Specific Item
if ($global:createdItemId) {
    Write-Host "`nTest 4: Get Specific Data Item" -ForegroundColor $normalColor
    try {
        $response = Invoke-RestMethod -Uri "$ProducerUrl/api/data/$global:createdItemId" `
            -Method Get -SkipCertificateCheck
        Write-TestResult -TestName "Get Specific Item" -Success $true `
            -Details "Retrieved: $($response.name)"
        $testsPassed++
    } catch {
        Write-TestResult -TestName "Get Specific Item" -Success $false -Details $_.Exception.Message
        $testsFailed++
    }
}

# Test 5: Update Item
if ($global:createdItemId) {
    Write-Host "`nTest 5: Update Data Item" -ForegroundColor $normalColor
    
    # Get the current item first
    $currentItem = Invoke-RestMethod -Uri "$ProducerUrl/api/data/$global:createdItemId" `
        -Method Get -SkipCertificateCheck
    
    $currentItem.description = "Updated by test script"
    $currentItem.value = 999.99
    $updatedItem = $currentItem | ConvertTo-Json
    
    try {
        Invoke-RestMethod -Uri "$ProducerUrl/api/data/$global:createdItemId" `
            -Method Put -Body $updatedItem -ContentType "application/json" -SkipCertificateCheck
        Write-TestResult -TestName "Update Data Item" -Success $true `
            -Details "Updated item $global:createdItemId"
        $testsPassed++
    } catch {
        Write-TestResult -TestName "Update Data Item" -Success $false -Details $_.Exception.Message
        $testsFailed++
    }
}

# Test 6: Swagger UI Access
Write-Host "`nTest 6: Swagger UI Access" -ForegroundColor $normalColor
try {
    $response = Invoke-WebRequest -Uri "$ProducerUrl/swagger/index.html" `
        -Method Get -SkipCertificateCheck
    $success = $response.Content.Contains("Swagger UI")
    Write-TestResult -TestName "Swagger UI Access" -Success $success `
        -Details "Swagger UI is accessible"
    if ($success) { $testsPassed++ } else { $testsFailed++ }
} catch {
    Write-TestResult -TestName "Swagger UI Access" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# ============================================
# CONSUMER API TESTS
# ============================================

Write-TestHeader "CONSUMER API TESTS"

# Test 7: Consumer Health Check
Write-Host "`nTest 7: Consumer API Health Check" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/health" -Method Get -SkipCertificateCheck
    Write-TestResult -TestName "Consumer Health Check" -Success $true -Details "Response: $response"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Consumer Health Check" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 8: Get Cached Data
Write-Host "`nTest 8: Get Cached Data" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/api/data" -Method Get -SkipCertificateCheck
    $count = $response.Count
    Write-TestResult -TestName "Get Cached Data" -Success $true -Details "Found $count cached items"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Get Cached Data" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 9: Send Batch to Consumer
Write-Host "`nTest 9: Send Batch to Consumer" -ForegroundColor $normalColor
$batch = @(
    @{
        id = 1001
        name = "Batch Item 1"
        description = "Test batch item"
        value = 25.5
        category = "Batch"
        isActive = $true
        createdAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        lastUpdated = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        cachedAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
    },
    @{
        id = 1002
        name = "Batch Item 2"
        description = "Another test item"
        value = 35.5
        category = "Batch"
        isActive = $false
        createdAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        lastUpdated = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        cachedAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
    }
) | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/api/data/batch" -Method Post `
        -Body $batch -ContentType "application/json" -SkipCertificateCheck
    Write-TestResult -TestName "Send Batch" -Success $true `
        -Details "Batch sent successfully: $($response.message)"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Send Batch" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 10: Get Cache Statistics
Write-Host "`nTest 10: Get Cache Statistics" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/api/data/stats" -Method Get -SkipCertificateCheck
    Write-TestResult -TestName "Cache Statistics" -Success $true `
        -Details "Total Items: $($response.TotalItems)"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Cache Statistics" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 11: Get Specific Cached Item
Write-Host "`nTest 11: Get Specific Cached Item" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/api/data/1001" -Method Get -SkipCertificateCheck
    Write-TestResult -TestName "Get Cached Item" -Success $true `
        -Details "Retrieved: $($response.name)"
    $testsPassed++
} catch {
    Write-TestResult -TestName "Get Cached Item" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# Test 12: Clear Cache
Write-Host "`nTest 12: Clear Cache" -ForegroundColor $normalColor
try {
    $response = Invoke-RestMethod -Uri "$ConsumerUrl/api/data/clear" -Method Delete -SkipCertificateCheck
    Write-TestResult -TestName "Clear Cache" -Success $true `
        -Details $response.message
    $testsPassed++
} catch {
    Write-TestResult -TestName "Clear Cache" -Success $false -Details $_.Exception.Message
    $testsFailed++
}

# ============================================
# DATA FLOW TEST
# ============================================

Write-TestHeader "DATA FLOW TEST (30s wait)"

# Test 13: Test automatic data transfer
Write-Host "`nTest 13: Automatic Data Transfer (Producer -> Consumer)" -ForegroundColor $normalColor
Write-Host "Creating active items in Producer and waiting for transfer..." -ForegroundColor $infoColor

# Create multiple active items
$activeItems = @()
for ($i = 1; $i -le 3; $i++) {
    $item = @{
        name = "Active Item $i"
        description = "Will be transferred to consumer"
        value = 10.0 * $i
        category = "Transfer"
        isActive = $true
    } | ConvertTo-Json
    
    try {
        $response = Invoke-RestMethod -Uri "$ProducerUrl/api/data" -Method Post `
            -Body $item -ContentType "application/json" -SkipCertificateCheck
        $activeItems += $response
        Write-Host "  Created: $($response.name) (ID: $($response.id))" -ForegroundColor $normalColor
    } catch {
        Write-Host "  Failed to create item $i" -ForegroundColor $errorColor
    }
}

if ($activeItems.Count -gt 0) {
    Write-Host "Waiting 35 seconds for background transfer service..." -ForegroundColor $infoColor
    Start-Sleep -Seconds 35
    
    try {
        $cachedData = Invoke-RestMethod -Uri "$ConsumerUrl/api/data" -Method Get -SkipCertificateCheck
        $transferredCount = ($cachedData | Where-Object { $_.category -eq "Transfer" }).Count
        
        if ($transferredCount -gt 0) {
            Write-TestResult -TestName "Data Transfer" -Success $true `
                -Details "$transferredCount items transferred successfully"
            $testsPassed++
        } else {
            Write-TestResult -TestName "Data Transfer" -Success $false `
                -Details "No items were transferred"
            $testsFailed++
        }
    } catch {
        Write-TestResult -TestName "Data Transfer" -Success $false -Details $_.Exception.Message
        $testsFailed++
    }
} else {
    Write-TestResult -TestName "Data Transfer" -Success $false -Details "Could not create test items"
    $testsFailed++
}

# ============================================
# CLEANUP
# ============================================

Write-TestHeader "CLEANUP"

# Delete created items
if ($global:createdItemId) {
    Write-Host "Cleaning up test data..." -ForegroundColor $normalColor
    try {
        Invoke-RestMethod -Uri "$ProducerUrl/api/data/$global:createdItemId" `
            -Method Delete -SkipCertificateCheck
        Write-Host "  Deleted item $global:createdItemId" -ForegroundColor $successColor
    } catch {
        Write-Host "  Failed to delete item $global:createdItemId" -ForegroundColor $errorColor
    }
}

foreach ($item in $activeItems) {
    try {
        Invoke-RestMethod -Uri "$ProducerUrl/api/data/$($item.id)" `
            -Method Delete -SkipCertificateCheck
        Write-Host "  Deleted item $($item.id)" -ForegroundColor $successColor
    } catch {
        Write-Host "  Failed to delete item $($item.id)" -ForegroundColor $errorColor
    }
}

# ============================================
# SUMMARY
# ============================================

Write-TestHeader "TEST SUMMARY"
Write-Host "Tests Passed: $testsPassed" -ForegroundColor $successColor
Write-Host "Tests Failed: $testsFailed" -ForegroundColor $errorColor

$totalTests = $testsPassed + $testsFailed
if ($totalTests -gt 0) {
    $passRate = [math]::Round(($testsPassed / $totalTests) * 100, 2)
    Write-Host "Pass Rate: $passRate%" -ForegroundColor $(if ($passRate -ge 80) { $successColor } else { $errorColor })
}

# Exit with appropriate code
if ($testsFailed -eq 0) {
    Write-Host "`nAll tests passed successfully!" -ForegroundColor $successColor
    exit 0
} else {
    Write-Host "`nSome tests failed. Please review the results above." -ForegroundColor $errorColor
    exit 1
}