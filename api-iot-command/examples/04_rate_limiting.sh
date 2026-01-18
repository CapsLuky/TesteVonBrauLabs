#!/bin/bash

# Rate Limiting Examples
# This script demonstrates the rate limiting behavior of the API

API_BASE_URL="http://localhost:8000"

echo "=========================================="
echo "Rate Limiting Examples"
echo "=========================================="
echo ""

echo "The API enforces rate limiting of 100 requests per minute per IP address."
echo "This applies to /device/execute and /device/validate endpoints."
echo "The /health endpoint is NOT rate limited."
echo ""

# Example 1: Health endpoint is not rate limited
echo "Example 1: Health Endpoint - No Rate Limiting"
echo "--------------------------------------"
echo "Making 10 rapid requests to /health endpoint..."
echo ""

for i in {1..10}; do
    STATUS=$(curl -s -X GET "${API_BASE_URL}/health" -w "%{http_code}" -o /dev/null)
    echo "Request $i: HTTP $STATUS"
done

echo ""
echo "✓ All requests succeeded - /health is not rate limited"
echo ""
echo ""

# Example 2: Execute endpoint rate limiting
echo "Example 2: Execute Endpoint - Rate Limiting After 100 Requests"
echo "--------------------------------------"
echo "Note: This example makes 102 requests to demonstrate rate limiting."
echo "This may take a minute to complete."
echo ""

SUCCESS_COUNT=0
RATE_LIMITED_COUNT=0

for i in {1..102}; do
    RESPONSE=$(curl -s -X POST "${API_BASE_URL}/device/execute" \
      -H "Content-Type: application/json" \
      -d '{
        "device_id": "device-001",
        "command": "TEST",
        "parameters": []
      }' \
      -w "\n%{http_code}")
    
    HTTP_CODE=$(echo "$RESPONSE" | tail -n 1)
    
    if [ "$HTTP_CODE" == "200" ]; then
        SUCCESS_COUNT=$((SUCCESS_COUNT + 1))
        if [ $i -le 5 ] || [ $i -ge 98 ]; then
            echo "Request $i: HTTP $HTTP_CODE (Success)"
        elif [ $i -eq 6 ]; then
            echo "... (requests 6-97 omitted for brevity) ..."
        fi
    elif [ "$HTTP_CODE" == "429" ]; then
        RATE_LIMITED_COUNT=$((RATE_LIMITED_COUNT + 1))
        echo "Request $i: HTTP $HTTP_CODE (Rate Limited)"
        
        # Extract Retry-After header
        RETRY_AFTER=$(curl -s -X POST "${API_BASE_URL}/device/execute" \
          -H "Content-Type: application/json" \
          -d '{
            "device_id": "device-001",
            "command": "TEST",
            "parameters": []
          }' \
          -D - -o /dev/null | grep -i "retry-after" | cut -d' ' -f2 | tr -d '\r')
        
        if [ -n "$RETRY_AFTER" ]; then
            echo "  Retry-After: ${RETRY_AFTER} seconds"
        fi
    fi
done

echo ""
echo "Summary:"
echo "  Successful requests: $SUCCESS_COUNT"
echo "  Rate limited requests: $RATE_LIMITED_COUNT"
echo ""
echo ""

# Example 3: Rate limit response format
echo "Example 3: Rate Limit Response Format"
echo "--------------------------------------"
echo "After exceeding the rate limit, the API returns:"
echo ""
cat << 'EOF'
HTTP/1.1 429 Too Many Requests
Retry-After: 60
Content-Type: application/json

{
  "error": "Rate limit exceeded"
}
EOF
echo ""
echo ""

# Example 4: Checking rate limit headers
echo "Example 4: Inspecting Rate Limit Response"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -v -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "TEST",
    "parameters": []
  }'
EOF
echo ""
echo "When rate limited, look for:"
echo "  - HTTP Status: 429 Too Many Requests"
echo "  - Retry-After header: Number of seconds to wait"
echo ""
echo ""

# Example 5: Rate limit reset
echo "Example 5: Rate Limit Reset"
echo "--------------------------------------"
echo "Rate limits reset after 60 seconds (1 minute)."
echo "After waiting, you can make requests again."
echo ""
echo "To test rate limit reset:"
echo "1. Make 101 requests to trigger rate limiting"
echo "2. Wait 60 seconds"
echo "3. Make another request - it should succeed"
echo ""
echo ""

# Example 6: Different endpoints share rate limit
echo "Example 6: Rate Limit Applies Per IP Across Endpoints"
echo "--------------------------------------"
echo "The rate limit is shared across /device/execute and /device/validate."
echo "If you make 50 requests to /device/execute and 51 to /device/validate,"
echo "the 101st request will be rate limited."
echo ""
echo "Example:"
echo "  50 requests to /device/execute (all succeed)"
echo "  50 requests to /device/validate (all succeed)"
echo "  1 request to /device/execute (succeeds - 101st total)"
echo "  1 request to /device/validate (rate limited - 102nd total)"
echo ""
echo ""

echo "=========================================="
echo "Best Practices"
echo "=========================================="
echo ""
echo "1. Implement exponential backoff when receiving 429 responses"
echo "2. Respect the Retry-After header value"
echo "3. Cache health check results instead of polling frequently"
echo "4. Use batch operations when possible to reduce request count"
echo "5. Monitor your request rate to stay under the limit"
echo ""
echo ""

echo "=========================================="
echo "Testing Rate Limiting"
echo "=========================================="
echo ""
echo "To test rate limiting behavior:"
echo ""
echo "# Make 100 successful requests"
echo "for i in {1..100}; do"
echo "  curl -s -X POST http://localhost:8000/device/execute \\"
echo "    -H 'Content-Type: application/json' \\"
echo "    -d '{\"device_id\":\"test\",\"command\":\"TEST\",\"parameters\":[]}' \\"
echo "    -w '%{http_code}\n' -o /dev/null"
echo "done"
echo ""
echo "# The 101st request should return 429"
echo "curl -v -X POST http://localhost:8000/device/execute \\"
echo "  -H 'Content-Type: application/json' \\"
echo "  -d '{\"device_id\":\"test\",\"command\":\"TEST\",\"parameters\":[]}'"
echo ""
echo ""

echo "=========================================="
echo "Notes"
echo "=========================================="
echo "- Rate limit: 100 requests per minute per IP address"
echo "- Applies to: /device/execute and /device/validate"
echo "- Excluded: /health endpoint"
echo "- Reset: Every 60 seconds (sliding window)"
echo "- Response: HTTP 429 with Retry-After header"
echo "- Tracking: Based on client IP address"
echo ""
