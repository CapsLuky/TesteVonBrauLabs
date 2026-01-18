#!/bin/bash

# Validate Connection Endpoint Examples
# This script demonstrates how to use the /device/validate endpoint

API_BASE_URL="http://localhost:8000"

echo "=========================================="
echo "Validate Connection Endpoint Examples"
echo "=========================================="
echo ""

# Example 1: Validate connection - Basic
echo "Example 1: Basic Connection Validation (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001"
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001"
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 2: Validate connection with host and port
echo "Example 2: Validation with Explicit Host and Port (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "host": "192.168.1.100",
    "port": 23
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "host": "192.168.1.100",
    "port": 23
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 3: Validate connection - Different port
echo "Example 3: Validation with Custom Port (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "host": "192.168.1.101",
    "port": 8080
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "host": "192.168.1.101",
    "port": 8080
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 4: Extract connection status
echo "Example 4: Extract Connection Status"
echo "--------------------------------------"
CONNECTED=$(curl -s -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-004"
  }' | jq -r '.connected')

if [ "$CONNECTED" == "true" ]; then
    echo "✓ Device is connected"
else
    echo "✗ Device is not connected"
fi
echo ""
echo ""

# Example 5: Measure response time
echo "Example 5: Check Response Time"
echo "--------------------------------------"
RESPONSE=$(curl -s -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-005"
  }')

RESPONSE_TIME=$(echo "$RESPONSE" | jq -r '.response_time_ms')
echo "Response time: ${RESPONSE_TIME}ms"
echo ""
echo ""

echo "=========================================="
echo "Error Cases"
echo "=========================================="
echo ""

# Example 6: Validation error - Missing device_id
echo "Example 6: Validation Error - Missing device_id (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "host": "192.168.1.100",
    "port": 23
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "host": "192.168.1.100",
    "port": 23
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 7: Validation error - Invalid device_id format
echo "Example 7: Validation Error - Invalid device_id Format (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device@001"
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device@001"
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 8: Validation error - Invalid port number
echo "Example 8: Validation Error - Port Out of Range (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "port": 0
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "port": 0
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 9: Validation error - Wrong data type
echo "Example 9: Validation Error - Wrong Data Type for Port (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "port": "23"
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "port": "23"
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 10: Connection failure (graceful)
echo "Example 10: Connection Failure - Device Unreachable (HTTP 200)"
echo "--------------------------------------"
echo "Note: In production mode with an unreachable device, this returns HTTP 200"
echo "with connected=false. In mock mode, it typically returns connected=true."
echo ""
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "unreachable-device",
    "host": "192.168.1.254",
    "port": 9999
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/validate" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "unreachable-device",
    "host": "192.168.1.254",
    "port": 9999
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

echo "=========================================="
echo "Expected Response Formats"
echo "=========================================="
echo ""

echo "Success Response (Device Connected):"
cat << 'EOF'
{
  "device_id": "device-001",
  "connected": true,
  "response_time_ms": 45
}
EOF
echo ""
echo ""

echo "Success Response (Device Not Connected):"
cat << 'EOF'
{
  "device_id": "device-001",
  "connected": false,
  "error": "Connection refused"
}
EOF
echo ""
echo ""

echo "Timeout Response (HTTP 200):"
cat << 'EOF'
{
  "device_id": "device-001",
  "connected": false,
  "error": "Validation timeout after 5 seconds"
}
EOF
echo ""
echo ""

echo "Validation Error Response (HTTP 422):"
cat << 'EOF'
{
  "detail": [
    {
      "type": "missing",
      "loc": ["body", "device_id"],
      "msg": "Field required",
      "input": {...}
    }
  ]
}
EOF
echo ""
echo ""

echo "=========================================="
echo "Notes"
echo "=========================================="
echo "- Rate limited to 100 requests per minute per IP"
echo "- Validation completes within 5 seconds (timeout)"
echo "- Connection failures return HTTP 200 with connected=false"
echo "- Only validation errors return HTTP 422"
echo "- device_id must contain only alphanumeric, hyphens, underscores"
echo "- host and port are optional if device is registered"
echo "- In mock mode, validation typically succeeds"
echo "- In production mode, real TCP connection is attempted"
echo "- Connection is closed immediately after validation"
echo ""
