# Quick Reference - API Curl Commands

This document provides a quick reference for all API endpoints with copy-paste ready curl commands.

## Base URL

```bash
API_BASE_URL="http://localhost:8000"
```

---

## 1. Health Check

### Basic Health Check

```bash
curl -X GET http://localhost:8000/health
```

### Health Check with Pretty JSON

```bash
curl -X GET http://localhost:8000/health | jq '.'
```

**Expected Response:**
```json
{
  "service": "device-agent-api",
  "version": "1.0.0",
  "status": "healthy",
  "uptime_seconds": 3600,
  "mock_mode": true
}
```

---

## 2. Execute Command

### Read Sensor Temperature

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
```

### Read Multiple Sensors

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "command": "READ_SENSOR",
    "parameters": ["temperature", "humidity"]
  }'
```

### Set Valve State

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "valve-001",
    "command": "SET_VALVE",
    "parameters": ["open"]
  }'
```

### Command Without Parameters

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "command": "GET_STATUS",
    "parameters": []
  }'
```

### Command with Explicit Host and Port

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-004",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "host": "192.168.1.100",
    "port": 23
  }'
```

**Expected Success Response:**
```json
{
  "success": true,
  "data": {
    "temperature": 25.5,
    "humidity": 60.2
  },
  "execution_time_ms": 150
}
```

**Expected Error Response (Connection Failed):**
```json
{
  "success": false,
  "error": {
    "code": "CONNECTION_FAILED",
    "message": "Failed to connect to device device-001"
  }
}
```

**Expected Error Response (Timeout):**
```json
{
  "success": false,
  "error": {
    "code": "DEVICE_TIMEOUT",
    "message": "Operation timed out - device did not respond within the configured timeout period"
  }
}
```

---

## 3. Validate Connection

### Basic Connection Validation

```bash
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001"
  }'
```

### Validation with Explicit Host and Port

```bash
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-002",
    "host": "192.168.1.100",
    "port": 23
  }'
```

### Validation with Custom Port

```bash
curl -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-003",
    "host": "192.168.1.101",
    "port": 8080
  }'
```

**Expected Success Response (Connected):**
```json
{
  "device_id": "device-001",
  "connected": true,
  "response_time_ms": 45
}
```

**Expected Success Response (Not Connected):**
```json
{
  "device_id": "device-001",
  "connected": false,
  "error": "Connection refused"
}
```

**Expected Timeout Response:**
```json
{
  "device_id": "device-001",
  "connected": false,
  "error": "Validation timeout after 5 seconds"
}
```

---

## 4. Error Examples

### Missing Required Field (HTTP 422)

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
```

### Invalid device_id Format (HTTP 422)

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device@001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"]
  }'
```

### Invalid Command Format (HTTP 422)

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ-SENSOR",
    "parameters": ["temperature"]
  }'
```

### Invalid Port Number (HTTP 422)

```bash
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{
    "device_id": "device-001",
    "command": "READ_SENSOR",
    "parameters": ["temperature"],
    "port": 99999
  }'
```

---

## 5. Rate Limiting

### Test Rate Limiting (100 requests)

```bash
for i in {1..102}; do
  curl -s -X POST http://localhost:8000/device/execute \
    -H "Content-Type: application/json" \
    -d '{"device_id":"test","command":"TEST","parameters":[]}' \
    -w "%{http_code}\n" -o /dev/null
done
```

**Expected Rate Limit Response (HTTP 429):**
```json
{
  "error": "Rate limit exceeded"
}
```

**Response Headers:**
```
HTTP/1.1 429 Too Many Requests
Retry-After: 60
```

---

## 6. Useful Curl Options

### Show HTTP Status Code

```bash
curl -w "\nHTTP Status: %{http_code}\n" [URL]
```

### Show Response Headers

```bash
curl -v [URL]
```

### Show Only Headers

```bash
curl -I [URL]
```

### Pretty Print JSON Response

```bash
curl [URL] | jq '.'
```

### Save Response to File

```bash
curl -o response.json [URL]
```

### Silent Mode (No Progress Bar)

```bash
curl -s [URL]
```

### Follow Redirects

```bash
curl -L [URL]
```

### Set Timeout

```bash
curl --max-time 30 [URL]
```

---

## 7. Common Patterns

### Check if API is Running

```bash
if curl -s http://localhost:8000/health > /dev/null; then
    echo "API is running"
else
    echo "API is not running"
fi
```

### Extract Specific Field from Response

```bash
# Get service version
curl -s http://localhost:8000/health | jq -r '.version'

# Get connection status
curl -s -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{"device_id":"device-001"}' | jq -r '.connected'
```

### Loop Through Multiple Devices

```bash
for device in device-001 device-002 device-003; do
    echo "Testing $device..."
    curl -s -X POST http://localhost:8000/device/validate \
      -H "Content-Type: application/json" \
      -d "{\"device_id\":\"$device\"}" | jq '.'
done
```

### Measure Response Time

```bash
curl -w "\nTime: %{time_total}s\n" -o /dev/null -s http://localhost:8000/health
```

---

## 8. Environment Variables

### Set Base URL

```bash
export API_BASE_URL="http://localhost:8000"
curl -X GET $API_BASE_URL/health
```

### Use Different Environments

```bash
# Development
export API_BASE_URL="http://localhost:8000"

# Staging
export API_BASE_URL="http://staging.example.com"

# Production
export API_BASE_URL="http://api.example.com"
```

---

## 9. Validation Rules

### device_id
- Must contain only alphanumeric characters, hyphens, and underscores
- Length: 1-100 characters
- Examples: `device-001`, `sensor_temp_01`, `valve123`

### command
- Must contain only alphanumeric characters and underscores
- Length: 1-50 characters
- Automatically converted to uppercase
- Examples: `READ_SENSOR`, `SET_VALVE`, `GET_STATUS`

### parameters
- Optional list of strings
- Can be empty array `[]`
- Examples: `["temperature"]`, `["temperature", "humidity"]`, `[]`

### host
- Optional IP address or hostname
- Required if device is not registered
- Examples: `192.168.1.100`, `device.local`

### port
- Optional TCP port number
- Range: 1-65535
- Required if device is not registered
- Examples: `23`, `8080`, `9000`

---

## 10. HTTP Status Codes

| Status Code | Meaning | When It Occurs |
|-------------|---------|----------------|
| 200 | OK | Request succeeded |
| 422 | Unprocessable Entity | Validation error (invalid request format) |
| 429 | Too Many Requests | Rate limit exceeded |
| 500 | Internal Server Error | Unexpected server error |
| 503 | Service Unavailable | Device connection failed |
| 504 | Gateway Timeout | Device did not respond in time |

---

## 11. Error Codes

| Error Code | HTTP Status | Description |
|------------|-------------|-------------|
| VALIDATION_ERROR | 422 | Request validation failed |
| CONNECTION_FAILED | 503 | Could not connect to device |
| DEVICE_TIMEOUT | 504 | Device did not respond in time |
| INTERNAL_ERROR | 500 | Unexpected server error |

---

## 12. Tips and Tricks

### Test All Endpoints Quickly

```bash
# Health check
curl -s http://localhost:8000/health | jq '.status'

# Execute command
curl -s -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{"device_id":"test","command":"TEST","parameters":[]}' | jq '.success'

# Validate connection
curl -s -X POST http://localhost:8000/device/validate \
  -H "Content-Type: application/json" \
  -d '{"device_id":"test"}' | jq '.connected'
```

### Debug Request/Response

```bash
# Show full request and response
curl -v -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d '{"device_id":"test","command":"TEST","parameters":[]}'
```

### Save Request for Later

```bash
# Save to file
cat > request.json << EOF
{
  "device_id": "device-001",
  "command": "READ_SENSOR",
  "parameters": ["temperature"]
}
EOF

# Use saved request
curl -X POST http://localhost:8000/device/execute \
  -H "Content-Type: application/json" \
  -d @request.json
```

### Batch Testing

```bash
# Create test script
cat > test_api.sh << 'EOF'
#!/bin/bash
API_BASE_URL="http://localhost:8000"

echo "Testing health endpoint..."
curl -s $API_BASE_URL/health | jq '.status'

echo "Testing execute endpoint..."
curl -s -X POST $API_BASE_URL/device/execute \
  -H "Content-Type: application/json" \
  -d '{"device_id":"test","command":"TEST","parameters":[]}' | jq '.success'

echo "Testing validate endpoint..."
curl -s -X POST $API_BASE_URL/device/validate \
  -H "Content-Type: application/json" \
  -d '{"device_id":"test"}' | jq '.connected'
EOF

chmod +x test_api.sh
./test_api.sh
```

---

## Need Help?

- Check the main README.md for detailed documentation
- Review the OpenAPI documentation at http://localhost:8000/docs
- Run the example scripts in the examples/ directory
- Check the logs for detailed error messages
