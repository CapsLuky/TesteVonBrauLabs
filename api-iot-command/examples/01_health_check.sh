#!/bin/bash

# Health Check Endpoint Examples
# This script demonstrates how to use the /health endpoint

API_BASE_URL="http://localhost:8000"

echo "=========================================="
echo "Health Check Endpoint Examples"
echo "=========================================="
echo ""

# Example 1: Basic health check
echo "Example 1: Basic Health Check"
echo "--------------------------------------"
echo "Request:"
echo "curl -X GET ${API_BASE_URL}/health"
echo ""
echo "Response:"
curl -X GET "${API_BASE_URL}/health" \
  -H "Content-Type: application/json" \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 2: Health check with verbose output
echo "Example 2: Health Check with Verbose Output"
echo "--------------------------------------"
echo "Request:"
echo "curl -v -X GET ${API_BASE_URL}/health"
echo ""
echo "Response:"
curl -v -X GET "${API_BASE_URL}/health" \
  -H "Content-Type: application/json" \
  2>&1 | grep -E "(< HTTP|< Content-Type|{|\")"
echo ""
echo ""

# Example 3: Health check - extract specific fields
echo "Example 3: Extract Specific Fields"
echo "--------------------------------------"
echo "Extract service name:"
curl -s -X GET "${API_BASE_URL}/health" | jq -r '.service'
echo ""
echo "Extract version:"
curl -s -X GET "${API_BASE_URL}/health" | jq -r '.version'
echo ""
echo "Extract mock_mode status:"
curl -s -X GET "${API_BASE_URL}/health" | jq -r '.mock_mode'
echo ""
echo "Extract uptime:"
curl -s -X GET "${API_BASE_URL}/health" | jq -r '.uptime_seconds'
echo ""
echo ""

# Example 4: Health check - monitoring script
echo "Example 4: Monitoring Script (Check if API is healthy)"
echo "--------------------------------------"
STATUS=$(curl -s -X GET "${API_BASE_URL}/health" | jq -r '.status')
if [ "$STATUS" == "healthy" ]; then
    echo "✓ API is healthy"
else
    echo "✗ API is not healthy"
fi
echo ""
echo ""

echo "=========================================="
echo "Expected Response Format"
echo "=========================================="
echo ""
cat << 'EOF'
{
  "service": "device-agent-api",
  "version": "1.0.0",
  "status": "healthy",
  "uptime_seconds": 3600,
  "mock_mode": true
}
EOF
echo ""
echo ""

echo "=========================================="
echo "Notes"
echo "=========================================="
echo "- The /health endpoint is NOT rate limited"
echo "- Response time should be < 100ms"
echo "- No external connections are made"
echo "- uptime_seconds increases with each request"
echo "- mock_mode indicates if the API is in mock or production mode"
echo ""
