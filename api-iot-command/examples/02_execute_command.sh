#!/bin/bash

# Execute Command Endpoint Examples
# This script demonstrates how to use the /device/execute endpoint

API_BASE_URL="http://localhost:8000"

echo "=========================================="
echo "Execute Command Endpoint Examples"
echo "=========================================="
echo ""

# Example 1: Execute command - Read sensor temperature
echo "Example 1: Read Sensor Temperature (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 2: Execute command - Read multiple sensors
echo "Example 2: Read Multiple Sensors (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "command": "READ_SENSOR",
    "parameters": ["temperature", "humidity"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "command": "READ_SENSOR",
    "parameters": ["temperature", "humidity"]
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 3: Execute command - Set valve
echo "Example 3: Set Valve State (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "valve-001",
    "command": "SET_VALVE",
    "parameters": ["open"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "valve-001",
    "command": "SET_VALVE",
    "parameters": ["open"]
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 4: Execute command - No parameters
echo "Example 4: Command Without Parameters (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "command": "GET_STATUS",
    "parameters": []
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "command": "GET_STATUS",
    "parameters": []
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 5: Execute command with host and port
echo "Example 5: Command with Explicit Host and Port (Success)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-004",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "host": "192.168.1.100",
    "port": 23
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-004",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "host": "192.168.1.100",
    "port": 23
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

echo "=========================================="
echo "Error Cases"
echo "=========================================="
echo ""

# Example 6: Validation error - Missing required field
echo "Example 6: Validation Error - Missing device_id (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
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
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device@001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device@001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 8: Validation error - Invalid command format
echo "Example 8: Validation Error - Invalid Command Format (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ-SENSOR",
    "parameters": ["temperature"]
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ-SENSOR",
    "parameters": ["temperature"]
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 9: Validation error - Invalid port number
echo "Example 9: Validation Error - Invalid Port Number (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "port": 99999
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "port": 99999
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

# Example 10: Validation error - Wrong data type
echo "Example 10: Validation Error - Wrong Data Type (HTTP 422)"
echo "--------------------------------------"
echo "Request:"
cat << 'EOF'
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": "temperature"
  }'
EOF
echo ""
echo "Response:"
curl -X POST "${API_BASE_URL}/device/execute" \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": "temperature"
  }' \
  -w "\nHTTP Status: %{http_code}\n" \
  -s | jq '.'
echo ""
echo ""

echo "=========================================="
echo "Expected Response Formats"
echo "=========================================="
echo ""

echo "Success Response:"
cat << 'EOF'
{
  "success": true,
  "data": {
    "temperature": 25.5,
    "humidity": 60.2
  },
  "execution_time_ms": 150
}
EOF
echo ""
echo ""

echo "Connection Error Response (HTTP 503):"
cat << 'EOF'
{
  "success": false,
  "error": {
    "code": "CONNECTION_FAILED",
    "message": "Failed to connect to device device-001"
  }
}
EOF
echo ""
echo ""

echo "Timeout Error Response (HTTP 504):"
cat << 'EOF'
{
  "success": false,
  "error": {
    "code": "DEVICE_TIMEOUT",
    "message": "Operation timed out - device did not respond within the configured timeout period"
  }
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
echo "- Commands are automatically converted to uppercase"
echo "- device_id must contain only alphanumeric, hyphens, underscores"
echo "- command must contain only alphanumeric and underscores"
echo "- parameters is optional (defaults to empty list)"
echo "- host and port are optional if device is registered"
echo "- In mock mode, responses are simulated (100-500ms delay)"
echo "- In production mode, real TCP connections are established"
echo ""
