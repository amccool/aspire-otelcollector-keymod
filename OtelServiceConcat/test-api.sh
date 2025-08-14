#!/bin/bash

# Bash Test Script for OtelServiceConcat APIs
# Run this script after starting the Aspire application

# Default URLs
PRODUCER_URL="${PRODUCER_URL:-https://localhost:7049}"
CONSUMER_URL="${CONSUMER_URL:-https://localhost:7062}"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Test counters
TESTS_PASSED=0
TESTS_FAILED=0

# Function to print test header
print_header() {
    echo -e "\n${YELLOW}========================================"
    echo -e " $1"
    echo -e "========================================${NC}"
}

# Function to print test result
print_result() {
    local test_name=$1
    local success=$2
    local details=$3
    
    if [ "$success" = "true" ]; then
        echo -e "${GREEN}[PASS]${NC} $test_name"
        ((TESTS_PASSED++))
    else
        echo -e "${RED}[FAIL]${NC} $test_name"
        ((TESTS_FAILED++))
    fi
    
    if [ -n "$details" ]; then
        echo "       $details"
    fi
}

# ============================================
# PRODUCER API TESTS
# ============================================

print_header "PRODUCER API TESTS"

# Test 1: Health Check
echo -e "\nTest 1: Producer API Health Check"
response=$(curl -sk "$PRODUCER_URL/health" 2>/dev/null)
if [ "$response" = "Healthy" ]; then
    print_result "Producer Health Check" true "Response: $response"
else
    print_result "Producer Health Check" false "Response: $response"
fi

# Test 2: Get All Data
echo -e "\nTest 2: Get All Data Items"
response=$(curl -sk "$PRODUCER_URL/api/data" 2>/dev/null)
if [ $? -eq 0 ]; then
    count=$(echo "$response" | jq length 2>/dev/null || echo "0")
    print_result "Get All Data" true "Found $count items"
else
    print_result "Get All Data" false "Failed to get data"
fi

# Test 3: Create New Data Item
echo -e "\nTest 3: Create New Data Item"
new_item=$(cat <<EOF
{
    "name": "Test Sensor $RANDOM",
    "description": "Created by bash test script",
    "value": $(echo "scale=2; $RANDOM/1000" | bc),
    "category": "Test",
    "isActive": true
}
EOF
)

response=$(curl -sk -X POST "$PRODUCER_URL/api/data" \
    -H "Content-Type: application/json" \
    -d "$new_item" 2>/dev/null)

if [ $? -eq 0 ]; then
    created_id=$(echo "$response" | jq -r '.id' 2>/dev/null)
    created_name=$(echo "$response" | jq -r '.name' 2>/dev/null)
    print_result "Create Data Item" true "Created item with ID: $created_id, Name: $created_name"
else
    print_result "Create Data Item" false "Failed to create item"
fi

# Test 4: Get Specific Item
if [ -n "$created_id" ]; then
    echo -e "\nTest 4: Get Specific Data Item"
    response=$(curl -sk "$PRODUCER_URL/api/data/$created_id" 2>/dev/null)
    if [ $? -eq 0 ]; then
        item_name=$(echo "$response" | jq -r '.name' 2>/dev/null)
        print_result "Get Specific Item" true "Retrieved: $item_name"
    else
        print_result "Get Specific Item" false "Failed to get item"
    fi
fi

# Test 5: Update Item
if [ -n "$created_id" ]; then
    echo -e "\nTest 5: Update Data Item"
    
    # Get current item and update it
    current_item=$(curl -sk "$PRODUCER_URL/api/data/$created_id" 2>/dev/null)
    updated_item=$(echo "$current_item" | jq '.description = "Updated by test script" | .value = 999.99')
    
    response=$(curl -sk -X PUT "$PRODUCER_URL/api/data/$created_id" \
        -H "Content-Type: application/json" \
        -d "$updated_item" 2>/dev/null)
    
    if [ $? -eq 0 ]; then
        print_result "Update Data Item" true "Updated item $created_id"
    else
        print_result "Update Data Item" false "Failed to update item"
    fi
fi

# Test 6: Swagger UI Access
echo -e "\nTest 6: Swagger UI Access"
response=$(curl -sk "$PRODUCER_URL/swagger/index.html" 2>/dev/null)
if [[ "$response" == *"Swagger UI"* ]]; then
    print_result "Swagger UI Access" true "Swagger UI is accessible"
else
    print_result "Swagger UI Access" false "Swagger UI not found"
fi

# ============================================
# CONSUMER API TESTS
# ============================================

print_header "CONSUMER API TESTS"

# Test 7: Consumer Health Check
echo -e "\nTest 7: Consumer API Health Check"
response=$(curl -sk "$CONSUMER_URL/health" 2>/dev/null)
if [ "$response" = "Healthy" ]; then
    print_result "Consumer Health Check" true "Response: $response"
else
    print_result "Consumer Health Check" false "Response: $response"
fi

# Test 8: Get Cached Data
echo -e "\nTest 8: Get Cached Data"
response=$(curl -sk "$CONSUMER_URL/api/data" 2>/dev/null)
if [ $? -eq 0 ]; then
    count=$(echo "$response" | jq length 2>/dev/null || echo "0")
    print_result "Get Cached Data" true "Found $count cached items"
else
    print_result "Get Cached Data" false "Failed to get cached data"
fi

# Test 9: Send Batch to Consumer
echo -e "\nTest 9: Send Batch to Consumer"
batch=$(cat <<EOF
[
    {
        "id": 1001,
        "name": "Batch Item 1",
        "description": "Test batch item",
        "value": 25.5,
        "category": "Batch",
        "isActive": true,
        "createdAt": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)",
        "lastUpdated": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)",
        "cachedAt": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)"
    },
    {
        "id": 1002,
        "name": "Batch Item 2",
        "description": "Another test item",
        "value": 35.5,
        "category": "Batch",
        "isActive": false,
        "createdAt": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)",
        "lastUpdated": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)",
        "cachedAt": "$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)"
    }
]
EOF
)

response=$(curl -sk -X POST "$CONSUMER_URL/api/data/batch" \
    -H "Content-Type: application/json" \
    -d "$batch" 2>/dev/null)

if [ $? -eq 0 ]; then
    message=$(echo "$response" | jq -r '.message' 2>/dev/null)
    print_result "Send Batch" true "Batch sent: $message"
else
    print_result "Send Batch" false "Failed to send batch"
fi

# Test 10: Get Cache Statistics
echo -e "\nTest 10: Get Cache Statistics"
response=$(curl -sk "$CONSUMER_URL/api/data/stats" 2>/dev/null)
if [ $? -eq 0 ]; then
    total_items=$(echo "$response" | jq -r '.TotalItems' 2>/dev/null)
    print_result "Cache Statistics" true "Total Items: $total_items"
else
    print_result "Cache Statistics" false "Failed to get statistics"
fi

# Test 11: Get Specific Cached Item
echo -e "\nTest 11: Get Specific Cached Item"
response=$(curl -sk "$CONSUMER_URL/api/data/1001" 2>/dev/null)
if [ $? -eq 0 ]; then
    item_name=$(echo "$response" | jq -r '.name' 2>/dev/null)
    if [ "$item_name" != "null" ]; then
        print_result "Get Cached Item" true "Retrieved: $item_name"
    else
        print_result "Get Cached Item" false "Item not found in cache"
    fi
else
    print_result "Get Cached Item" false "Failed to get cached item"
fi

# Test 12: Clear Cache
echo -e "\nTest 12: Clear Cache"
response=$(curl -sk -X DELETE "$CONSUMER_URL/api/data/clear" 2>/dev/null)
if [ $? -eq 0 ]; then
    message=$(echo "$response" | jq -r '.message' 2>/dev/null)
    print_result "Clear Cache" true "$message"
else
    print_result "Clear Cache" false "Failed to clear cache"
fi

# ============================================
# DATA FLOW TEST
# ============================================

print_header "DATA FLOW TEST (30s wait)"

# Test 13: Test automatic data transfer
echo -e "\nTest 13: Automatic Data Transfer (Producer -> Consumer)"
echo "Creating active items in Producer and waiting for transfer..."

# Create multiple active items
active_items=()
for i in {1..3}; do
    item=$(cat <<EOF
{
    "name": "Active Item $i",
    "description": "Will be transferred to consumer",
    "value": $(echo "10.0 * $i" | bc),
    "category": "Transfer",
    "isActive": true
}
EOF
    )
    
    response=$(curl -sk -X POST "$PRODUCER_URL/api/data" \
        -H "Content-Type: application/json" \
        -d "$item" 2>/dev/null)
    
    if [ $? -eq 0 ]; then
        item_id=$(echo "$response" | jq -r '.id' 2>/dev/null)
        item_name=$(echo "$response" | jq -r '.name' 2>/dev/null)
        active_items+=($item_id)
        echo "  Created: $item_name (ID: $item_id)"
    else
        echo "  Failed to create item $i"
    fi
done

if [ ${#active_items[@]} -gt 0 ]; then
    echo "Waiting 35 seconds for background transfer service..."
    sleep 35
    
    response=$(curl -sk "$CONSUMER_URL/api/data" 2>/dev/null)
    if [ $? -eq 0 ]; then
        transferred_count=$(echo "$response" | jq '[.[] | select(.category == "Transfer")] | length' 2>/dev/null || echo "0")
        
        if [ "$transferred_count" -gt 0 ]; then
            print_result "Data Transfer" true "$transferred_count items transferred successfully"
        else
            print_result "Data Transfer" false "No items were transferred"
        fi
    else
        print_result "Data Transfer" false "Failed to check transferred items"
    fi
else
    print_result "Data Transfer" false "Could not create test items"
fi

# ============================================
# CLEANUP
# ============================================

print_header "CLEANUP"

# Delete created items
echo "Cleaning up test data..."

if [ -n "$created_id" ]; then
    curl -sk -X DELETE "$PRODUCER_URL/api/data/$created_id" 2>/dev/null
    if [ $? -eq 0 ]; then
        echo "  Deleted item $created_id"
    else
        echo "  Failed to delete item $created_id"
    fi
fi

for item_id in "${active_items[@]}"; do
    curl -sk -X DELETE "$PRODUCER_URL/api/data/$item_id" 2>/dev/null
    if [ $? -eq 0 ]; then
        echo "  Deleted item $item_id"
    else
        echo "  Failed to delete item $item_id"
    fi
done

# ============================================
# SUMMARY
# ============================================

print_header "TEST SUMMARY"
echo -e "${GREEN}Tests Passed: $TESTS_PASSED${NC}"
echo -e "${RED}Tests Failed: $TESTS_FAILED${NC}"

TOTAL_TESTS=$((TESTS_PASSED + TESTS_FAILED))
if [ $TOTAL_TESTS -gt 0 ]; then
    PASS_RATE=$(echo "scale=2; ($TESTS_PASSED * 100) / $TOTAL_TESTS" | bc)
    if (( $(echo "$PASS_RATE >= 80" | bc -l) )); then
        echo -e "${GREEN}Pass Rate: $PASS_RATE%${NC}"
    else
        echo -e "${RED}Pass Rate: $PASS_RATE%${NC}"
    fi
fi

# Exit with appropriate code
if [ $TESTS_FAILED -eq 0 ]; then
    echo -e "\n${GREEN}All tests passed successfully!${NC}"
    exit 0
else
    echo -e "\n${RED}Some tests failed. Please review the results above.${NC}"
    exit 1
fi