# API Examples

This directory contains practical examples for testing the Device Agent API using curl commands.

## Prerequisites

- The API server must be running (default: http://localhost:8000)
- curl must be installed on your system

## Quick Start

```bash
# Start the API server (in mock mode)
uvicorn app.main:app --reload

# Or using Docker
docker-compose up
```

## Available Examples

1. **Health Check** - Verify the API is running
2. **Execute Command** - Send commands to IoT devices
3. **Validate Connection** - Test device connectivity

## Example Files

- `01_health_check.sh` - Health check endpoint examples
- `02_execute_command.sh` - Command execution examples (success and error cases)
- `03_validate_connection.sh` - Connection validation examples

## Running Examples

Each example file can be executed directly:

```bash
# Make the script executable
chmod +x examples/01_health_check.sh

# Run the example
./examples/01_health_check.sh
```

Or copy individual curl commands from the files and run them in your terminal.

## API Base URL

All examples use `http://localhost:8000` as the base URL. If your API is running on a different host or port, update the `API_BASE_URL` variable in each script.

## Response Format

All API responses are in JSON format with the following structure:

### Success Response
```json
{
  "success": true,
  "data": { ... },
  "execution_time_ms": 150
}
```

### Error Response
```json
{
  "success": false,
  "error": {
    "code": "ERROR_CODE",
    "message": "Human-readable error description"
  }
}
```

## Error Codes

- `VALIDATION_ERROR` - Request validation failed (HTTP 422)
- `CONNECTION_FAILED` - Could not connect to device (HTTP 503)
- `DEVICE_TIMEOUT` - Device did not respond in time (HTTP 504)
- `RATE_LIMIT_EXCEEDED` - Too many requests (HTTP 429)
- `INTERNAL_ERROR` - Unexpected server error (HTTP 500)

## Rate Limiting

The API enforces rate limiting of 100 requests per minute per IP address for `/device/execute` and `/device/validate` endpoints. The `/health` endpoint is not rate limited.

When rate limit is exceeded, you'll receive:
- HTTP 429 status code
- `Retry-After` header indicating when to retry (in seconds)

## Mock Mode vs Production Mode

The API can run in two modes:

- **Mock Mode** (`USE_MOCK=true`): Simulates device responses without TCP connections
- **Production Mode** (`USE_MOCK=false`): Establishes real TCP connections to devices

All examples work in both modes. Mock mode is recommended for testing and development.
