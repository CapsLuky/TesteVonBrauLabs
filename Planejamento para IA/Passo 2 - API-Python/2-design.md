# Design Document: Python Device Agent API

## Overview

O Python Device Agent API é um serviço FastAPI que atua como proxy de comunicação entre um backend C# (.NET 10) e dispositivos IoT de agricultura de precisão. O sistema traduz requisições HTTP REST em comandos TCP/Telnet, gerencia conexões assíncronas com dispositivos, e retorna respostas estruturadas em JSON.

A arquitetura segue princípios de Clean Architecture com separação clara de responsabilidades:
- **API Layer**: Endpoints FastAPI com validação Pydantic
- **Service Layer**: Lógica de negócio e orquestração
- **Infrastructure Layer**: Comunicação TCP/Telnet e configuração

O sistema opera em dois modos:
1. **Mock Mode**: Simula dispositivos IoT para desenvolvimento e testes
2. **Production Mode**: Estabelece conexões TCP reais com dispositivos físicos

## Architecture

### High-Level Architecture

```
┌─────────────────┐
│   Backend C#    │
│   (.NET 10)     │
└────────┬────────┘
         │ HTTP REST
         │ (JSON)
         ▼
┌─────────────────────────────────────────┐
│         FastAPI Application             │
│  ┌───────────────────────────────────┐  │
│  │      API Layer (Endpoints)        │  │
│  │  - /health                        │  │
│  │  - /device/execute                │  │
│  │  - /device/validate               │  │
│  └──────────────┬────────────────────┘  │
│                 │                        │
│  ┌──────────────▼────────────────────┐  │
│  │      Service Layer               │  │
│  │  - DeviceService                 │  │
│  │  - MockDeviceService             │  │
│  └──────────────┬────────────────────┘  │
│                 │                        │
│  ┌──────────────▼────────────────────┐  │
│  │   Infrastructure Layer           │  │
│  │  - TCPClient (asyncio)           │  │
│  │  - Configuration                 │  │
│  │  - Logging                       │  │
│  └───────────────────────────────────┘  │
└─────────────────┬───────────────────────┘
                  │ TCP/Telnet
                  │ (comando\r)
                  ▼
         ┌─────────────────┐
         │  IoT Devices    │
         │  (Agriculture)  │
         └─────────────────┘
```

### Component Interaction Flow

```
1. Backend C# → POST /device/execute
2. FastAPI validates request (Pydantic)
3. Rate limiter checks IP quota
4. DeviceService routes to Mock or Real implementation
5. TCPClient sends command via asyncio
6. Device responds with data\r
7. Response parsed and returned as JSON
8. Logging records transaction
```

## Components and Interfaces

### 1. API Layer Components

#### FastAPI Application (`app/main.py`)

```python
from fastapi import FastAPI, Request
from fastapi.middleware.cors import CORSMiddleware
from slowapi import Limiter
from slowapi.util import get_remote_address

app = FastAPI(
    title="Device Agent API",
    version="1.0.0",
    description="IoT Device Communication Proxy"
)

# Rate limiting
limiter = Limiter(key_func=get_remote_address)

# Middleware
app.add_middleware(CORSMiddleware, allow_origins=["*"])

# Endpoints
@app.get("/health")
async def health_check() -> HealthResponse

@app.post("/device/execute")
@limiter.limit("100/minute")
async def execute_command(request: CommandRequest) -> CommandResponse

@app.post("/device/validate")
@limiter.limit("100/minute")
async def validate_connection(request: ValidationRequest) -> ValidationResponse
```

**Responsibilities:**
- Define HTTP endpoints
- Apply rate limiting middleware
- Handle request/response serialization
- Delegate business logic to service layer

**Dependencies:**
- `DeviceService` for command execution
- `Config` for application settings
- Pydantic models for validation

---

#### Health Check Endpoint

```python
@app.get("/health")
async def health_check() -> HealthResponse:
    """
    Returns service health status.
    
    Returns:
        HealthResponse with service name, version, uptime, mock_mode status
    
    Performance: < 100ms
    """
```

**Response Format:**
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

#### Execute Command Endpoint

```python
@app.post("/device/execute")
@limiter.limit("100/minute")
async def execute_command(request: CommandRequest) -> CommandResponse:
    """
    Executes a command on an IoT device.
    
    Args:
        request: CommandRequest with device_id, command, parameters
    
    Returns:
        CommandResponse with success status and device response data
    
    Raises:
        HTTPException 503: Device connection failed
        HTTPException 504: Command execution timeout
        HTTPException 422: Invalid request format
    """
```

**Request Format:**
```json
{
  "device_id": "device-001",
  "command": "READ_SENSOR",
  "parameters": ["temperature", "humidity"]
}
```

**Response Format (Success):**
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

**Response Format (Error):**
```json
{
  "success": false,
  "error": {
    "code": "CONNECTION_FAILED",
    "message": "Failed to connect to device device-001"
  }
}
```

---

#### Validate Connection Endpoint

```python
@app.post("/device/validate")
@limiter.limit("100/minute")
async def validate_connection(request: ValidationRequest) -> ValidationResponse:
    """
    Validates connectivity to an IoT device.
    
    Args:
        request: ValidationRequest with device_id and optional host/port
    
    Returns:
        ValidationResponse with connectivity status
    
    Timeout: 5 seconds
    """
```

**Request Format:**
```json
{
  "device_id": "device-001",
  "host": "192.168.1.100",
  "port": 23
}
```

**Response Format:**
```json
{
  "device_id": "device-001",
  "connected": true,
  "response_time_ms": 45
}
```

---

### 2. Service Layer Components

#### DeviceService (`app/services/device_service.py`)

```python
class DeviceService:
    """
    Orchestrates device communication.
    Routes to mock or real implementation based on configuration.
    """
    
    def __init__(self, config: Config):
        self.config = config
        if config.use_mock:
            self.implementation = MockDeviceService()
        else:
            self.implementation = RealDeviceService(config)
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Executes command on device.
        
        Args:
            device_id: Unique device identifier
            command: Command name
            parameters: Command parameters
        
        Returns:
            Dict with device response data
        
        Raises:
            DeviceConnectionError: Connection failed
            DeviceTimeoutError: Command timeout
        """
    
    async def validate_connection(
        self, 
        device_id: str, 
        host: str, 
        port: int
    ) -> bool:
        """
        Validates device connectivity.
        
        Returns:
            True if device is reachable, False otherwise
        """
```

**Responsibilities:**
- Route requests to appropriate implementation (mock/real)
- Handle business logic errors
- Log command execution
- Measure execution time

---

#### MockDeviceService (`app/services/device_service.py`)

```python
class MockDeviceService:
    """
    Simulates IoT device responses for development.
    """
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Simulates device command execution.
        
        - Adds realistic delay (100-500ms)
        - Returns mock data based on command
        - Simulates occasional failures (5% rate)
        """
        await asyncio.sleep(random.uniform(0.1, 0.5))
        return self._generate_mock_response(command, parameters)
    
    def _generate_mock_response(
        self, 
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Generates realistic mock responses based on command type.
        """
```

**Mock Response Examples:**
- `READ_SENSOR temperature` → `{"temperature": 25.5}`
- `READ_SENSOR humidity` → `{"humidity": 60.2}`
- `SET_VALVE open` → `{"status": "open", "valve_id": "valve-001"}`

---

#### RealDeviceService (`app/services/device_service.py`)

```python
class RealDeviceService:
    """
    Handles real TCP/Telnet communication with IoT devices.
    """
    
    def __init__(self, config: Config):
        self.config = config
        self.tcp_client = TCPClient(timeout=config.tcp_timeout)
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Sends command to real device via TCP.
        
        Steps:
        1. Resolve device_id to host:port
        2. Format command with parameters
        3. Send via TCPClient
        4. Parse response
        5. Return structured data
        """
        host, port = self._resolve_device(device_id)
        formatted_command = self._format_command(command, parameters)
        response = await self.tcp_client.send_command(host, port, formatted_command)
        return self._parse_response(response)
```

---

### 3. Infrastructure Layer Components

#### TCPClient (`app/utils/tcp_client.py`)

```python
class TCPClient:
    """
    Asynchronous TCP/Telnet client using asyncio.
    """
    
    def __init__(self, timeout: int = 30):
        self.timeout = timeout
    
    async def send_command(
        self, 
        host: str, 
        port: int, 
        command: str
    ) -> str:
        """
        Sends command to device and waits for response.
        
        Protocol:
        - Send: "{command}\r"
        - Receive: Read until "\r"
        
        Args:
            host: Device IP address
            port: Device TCP port
            command: Formatted command string
        
        Returns:
            Device response string (without \r terminator)
        
        Raises:
            asyncio.TimeoutError: Command timeout
            ConnectionError: Failed to connect
        """
        reader, writer = await asyncio.wait_for(
            asyncio.open_connection(host, port),
            timeout=self.timeout
        )
        
        try:
            # Send command with \r terminator
            writer.write(f"{command}\r".encode())
            await writer.drain()
            
            # Read until \r terminator
            response = await asyncio.wait_for(
                self._read_until_terminator(reader),
                timeout=self.timeout
            )
            
            return response
        finally:
            writer.close()
            await writer.wait_closed()
    
    async def _read_until_terminator(self, reader: asyncio.StreamReader) -> str:
        """
        Reads data until \r terminator is found.
        """
        buffer = b""
        while True:
            chunk = await reader.read(1)
            if not chunk:
                raise ConnectionError("Connection closed by device")
            if chunk == b"\r":
                break
            buffer += chunk
        return buffer.decode()
    
    async def test_connection(self, host: str, port: int) -> bool:
        """
        Tests connectivity to device.
        
        Returns:
            True if connection succeeds, False otherwise
        """
        try:
            reader, writer = await asyncio.wait_for(
                asyncio.open_connection(host, port),
                timeout=5
            )
            writer.close()
            await writer.wait_closed()
            return True
        except Exception:
            return False
```

**Key Features:**
- Asynchronous I/O with asyncio
- Configurable timeout
- Proper connection cleanup
- Terminator-based protocol handling

---

#### Configuration (`app/config.py`)

```python
from pydantic_settings import BaseSettings

class Config(BaseSettings):
    """
    Application configuration from environment variables.
    """
    
    # Service
    service_name: str = "device-agent-api"
    service_version: str = "1.0.0"
    
    # Mock mode
    use_mock: bool = True
    
    # TCP settings
    tcp_timeout: int = 30
    
    # Rate limiting
    rate_limit: str = "100/minute"
    
    # Logging
    log_level: str = "INFO"
    log_format: str = "json"
    
    class Config:
        env_file = ".env"
        env_file_encoding = "utf-8"
```

**Environment Variables:**
- `USE_MOCK`: Enable/disable mock mode (default: true)
- `TCP_TIMEOUT`: TCP command timeout in seconds (default: 30)
- `RATE_LIMIT`: Rate limit per IP (default: "100/minute")
- `LOG_LEVEL`: Logging level (default: "INFO")

---

#### Logging (`app/utils/logger.py`)

```python
import logging
import json
from datetime import datetime

class JSONFormatter(logging.Formatter):
    """
    Formats log records as JSON.
    """
    
    def format(self, record: logging.LogRecord) -> str:
        log_data = {
            "timestamp": datetime.utcnow().isoformat(),
            "level": record.levelname,
            "message": record.getMessage(),
            "module": record.module,
            "function": record.funcName,
        }
        
        if hasattr(record, "device_id"):
            log_data["device_id"] = record.device_id
        
        if hasattr(record, "execution_time_ms"):
            log_data["execution_time_ms"] = record.execution_time_ms
        
        if record.exc_info:
            log_data["exception"] = self.formatException(record.exc_info)
        
        return json.dumps(log_data)

def setup_logging(config: Config):
    """
    Configures structured JSON logging.
    """
    handler = logging.StreamHandler()
    handler.setFormatter(JSONFormatter())
    
    logger = logging.getLogger()
    logger.setLevel(config.log_level)
    logger.addHandler(handler)
```

**Log Entry Example:**
```json
{
  "timestamp": "2024-01-15T10:30:45.123Z",
  "level": "INFO",
  "message": "Command executed successfully",
  "module": "device_service",
  "function": "execute_command",
  "device_id": "device-001",
  "execution_time_ms": 150
}
```

---

## Data Models

### Request Models (`app/models/request.py`)

```python
from pydantic import BaseModel, Field, validator
from typing import List, Optional

class CommandRequest(BaseModel):
    """
    Request model for device command execution.
    """
    device_id: str = Field(..., min_length=1, max_length=100, description="Unique device identifier")
    command: str = Field(..., min_length=1, max_length=50, description="Command name")
    parameters: List[str] = Field(default_factory=list, description="Command parameters")
    
    @validator("device_id")
    def validate_device_id(cls, v):
        if not v.replace("-", "").replace("_", "").isalnum():
            raise ValueError("device_id must contain only alphanumeric characters, hyphens, and underscores")
        return v
    
    @validator("command")
    def validate_command(cls, v):
        if not v.replace("_", "").isalnum():
            raise ValueError("command must contain only alphanumeric characters and underscores")
        return v.upper()

class ValidationRequest(BaseModel):
    """
    Request model for device connection validation.
    """
    device_id: str = Field(..., min_length=1, max_length=100)
    host: Optional[str] = Field(None, description="Device IP address (optional if device_id is registered)")
    port: Optional[int] = Field(None, ge=1, le=65535, description="Device TCP port")
```

### Response Models (`app/models/response.py`)

```python
from pydantic import BaseModel, Field
from typing import Any, Dict, Optional

class HealthResponse(BaseModel):
    """
    Health check response model.
    """
    service: str
    version: str
    status: str = "healthy"
    uptime_seconds: int
    mock_mode: bool

class ErrorDetail(BaseModel):
    """
    Error detail model.
    """
    code: str
    message: str

class CommandResponse(BaseModel):
    """
    Command execution response model.
    """
    success: bool
    data: Optional[Dict[str, Any]] = None
    error: Optional[ErrorDetail] = None
    execution_time_ms: Optional[int] = None

class ValidationResponse(BaseModel):
    """
    Connection validation response model.
    """
    device_id: str
    connected: bool
    response_time_ms: Optional[int] = None
    error: Optional[str] = None
```

### Internal Models

```python
class DeviceInfo(BaseModel):
    """
    Internal model for device registry.
    """
    device_id: str
    host: str
    port: int
    device_type: str

class CommandResult:
    """
    Internal result from command execution.
    """
    success: bool
    data: Dict[str, Any]
    execution_time_ms: int
    error: Optional[Exception] = None
```

---

## Correctness Properties

*A property is a characteristic or behavior that should hold true across all valid executions of a system—essentially, a formal statement about what the system should do. Properties serve as the bridge between human-readable specifications and machine-verifiable correctness guarantees.*


### Property 1: JSON Response Format Consistency

*For any* HTTP endpoint and any valid request, the response SHALL be in JSON format with Content-Type header set to "application/json".

**Validates: Requirements 1.4**

---

### Property 2: Request Validation Rejection

*For any* request with invalid data (missing required fields, wrong types, or invalid values), the Device_Agent SHALL return HTTP 422 with detailed validation error messages in JSON format.

**Validates: Requirements 1.5, 4.3, 4.5**

---

### Property 3: TCP Command Format Consistency

*For any* command name and list of parameters, the TCP_Client SHALL format the command as `{command} {param1} {param2} ... {paramN}\r` with space-separated parameters and carriage return terminator.

**Validates: Requirements 2.2**

---

### Property 4: TCP Response Terminator Handling

*For any* TCP response data stream, the TCP_Client SHALL read bytes until the `\r` terminator is encountered and return only the data before the terminator.

**Validates: Requirements 2.3**

---

### Property 5: Mock Mode Isolation

*For any* command execution when USE_MOCK is true, the Device_Agent SHALL return a response without establishing any TCP connections or performing network I/O.

**Validates: Requirements 3.2**

---

### Property 6: Production Mode TCP Connection

*For any* command execution when USE_MOCK is false, the Device_Agent SHALL establish a TCP connection to the target device before sending the command.

**Validates: Requirements 3.3**

---

### Property 7: Mock Response Time Bounds

*For any* command execution in mock mode, the response time SHALL be between 100ms and 500ms inclusive.

**Validates: Requirements 3.4**

---

### Property 8: Mock Response Format Consistency

*For any* command executed in mock mode, the response format SHALL match the structure of real device responses (same fields, same data types).

**Validates: Requirements 3.5**

---

### Property 9: Structured Logging Completeness

*For any* request processed by the Device_Agent, a structured JSON log entry SHALL be created containing timestamp, level, message, device_id (if applicable), and execution_time_ms (if applicable).

**Validates: Requirements 5.1, 5.3, 5.4**

---

### Property 10: Standardized Error Response Format

*For any* error condition (connection failure, timeout, validation error, or unexpected exception), the Device_Agent SHALL return a JSON response containing a success field (false), and an error object with code and message fields.

**Validates: Requirements 5.2**

---

### Property 11: Rate Limit Enforcement

*For any* IP address making more than 100 requests per minute to rate-limited endpoints, the 101st request SHALL be rejected with HTTP 429 status code and a Retry-After header.

**Validates: Requirements 6.1, 6.2**

---

### Property 12: Rate Limit Reset

*For any* IP address that has been rate-limited, after waiting 60 seconds, the IP SHALL be able to make requests again without receiving HTTP 429.

**Validates: Requirements 6.4**

---

### Property 13: Health Check Exemption from Rate Limiting

*For any* number of requests to the `/health` endpoint from a single IP address, none SHALL be rejected due to rate limiting.

**Validates: Requirements 6.5**

---

### Property 14: Configuration Validation at Startup

*For any* invalid configuration value (e.g., negative timeout, invalid log level), the Device_Agent SHALL fail to start and log a clear error message describing the invalid configuration.

**Validates: Requirements 7.5**

---

### Property 15: Health Check Response Completeness

*For any* request to the `/health` endpoint, the response SHALL include all required fields: service, version, status, uptime_seconds, and mock_mode.

**Validates: Requirements 9.2, 9.3**

---

### Property 16: Health Check No External Dependencies

*For any* request to the `/health` endpoint, the handler SHALL not make any network calls, database queries, or external service connections.

**Validates: Requirements 9.5**

---

### Property 17: Command Execution Timeout Enforcement

*For any* command execution where the device does not respond within the configured timeout period, the Device_Agent SHALL return an error response with HTTP 504 status code.

**Validates: Requirements 10.2, 10.5**

---

### Property 18: Successful Command Response Format

*For any* command execution that completes successfully, the Device_Agent SHALL return HTTP 200 with a JSON response containing success=true, data object with device response, and execution_time_ms.

**Validates: Requirements 10.3**

---

### Property 19: Connection Validation Timeout

*For any* connection validation request, the validation SHALL complete (success or failure) within 5 seconds.

**Validates: Requirements 11.2**

---

### Property 20: Connection Validation Response Consistency

*For any* connection validation request, the response SHALL include device_id, connected (boolean), and optionally response_time_ms or error message, regardless of success or failure.

**Validates: Requirements 11.3, 11.4**

---

### Property 21: Connection Validation Cleanup

*For any* connection validation request, any TCP connection opened during validation SHALL be closed before returning the response.

**Validates: Requirements 11.5**

---

### Property 22: Concurrent Request Handling

*For any* set of N concurrent requests to different devices, the Device_Agent SHALL process all requests asynchronously and return responses without blocking other requests.

**Validates: Requirements 12.5**

---

## Error Handling

### Error Categories

The system defines the following error categories with corresponding HTTP status codes:

1. **Validation Errors (HTTP 422)**
   - Invalid request format
   - Missing required fields
   - Type mismatches
   - Value constraint violations

2. **Connection Errors (HTTP 503)**
   - Device unreachable
   - TCP connection refused
   - Network errors

3. **Timeout Errors (HTTP 504)**
   - Command execution timeout
   - Device response timeout

4. **Rate Limit Errors (HTTP 429)**
   - Too many requests from IP
   - Includes Retry-After header

5. **Server Errors (HTTP 500)**
   - Unexpected exceptions
   - Internal server errors

### Error Response Format

All errors follow a standardized JSON format:

```json
{
  "success": false,
  "error": {
    "code": "ERROR_CODE",
    "message": "Human-readable error description"
  }
}
```

### Error Codes

- `VALIDATION_ERROR`: Request validation failed
- `CONNECTION_FAILED`: Could not connect to device
- `DEVICE_TIMEOUT`: Device did not respond in time
- `RATE_LIMIT_EXCEEDED`: Too many requests
- `INTERNAL_ERROR`: Unexpected server error
- `DEVICE_NOT_FOUND`: Device ID not registered

### Exception Handling Strategy

```python
# Global exception handler
@app.exception_handler(Exception)
async def global_exception_handler(request: Request, exc: Exception):
    logger.error(
        "Unexpected exception",
        exc_info=exc,
        extra={"path": request.url.path}
    )
    return JSONResponse(
        status_code=500,
        content={
            "success": False,
            "error": {
                "code": "INTERNAL_ERROR",
                "message": "An unexpected error occurred"
            }
        }
    )

# Specific exception handlers
@app.exception_handler(asyncio.TimeoutError)
async def timeout_handler(request: Request, exc: asyncio.TimeoutError):
    return JSONResponse(
        status_code=504,
        content={
            "success": False,
            "error": {
                "code": "DEVICE_TIMEOUT",
                "message": "Device did not respond within timeout period"
            }
        }
    )

@app.exception_handler(ConnectionError)
async def connection_handler(request: Request, exc: ConnectionError):
    return JSONResponse(
        status_code=503,
        content={
            "success": False,
            "error": {
                "code": "CONNECTION_FAILED",
                "message": str(exc)
            }
        }
    )
```

### Logging Error Context

All errors are logged with full context:

```python
logger.error(
    "Command execution failed",
    extra={
        "device_id": device_id,
        "command": command,
        "error_code": "CONNECTION_FAILED",
        "error_message": str(exc)
    },
    exc_info=True
)
```

---

## Testing Strategy

### Dual Testing Approach

The testing strategy employs both **unit tests** and **property-based tests** to ensure comprehensive coverage:

- **Unit tests**: Verify specific examples, edge cases, and error conditions
- **Property tests**: Verify universal properties across all inputs using randomized testing

Both approaches are complementary and necessary. Unit tests catch concrete bugs in specific scenarios, while property tests verify general correctness across a wide range of inputs.

### Property-Based Testing Configuration

**Library**: [Hypothesis](https://hypothesis.readthedocs.io/) for Python

**Configuration**:
- Minimum 100 iterations per property test
- Each property test references its design document property
- Tag format: `# Feature: python-device-agent-api, Property {number}: {property_text}`

**Example Property Test**:

```python
from hypothesis import given, strategies as st
import pytest

# Feature: python-device-agent-api, Property 3: TCP Command Format Consistency
@given(
    command=st.text(min_size=1, max_size=50, alphabet=st.characters(whitelist_categories=('Lu', 'Ll', 'Nd'))),
    parameters=st.lists(st.text(min_size=1, max_size=20), min_size=0, max_size=10)
)
@pytest.mark.property_test
def test_tcp_command_format_consistency(command, parameters):
    """
    Property 3: For any command and parameters, format should be correct.
    """
    tcp_client = TCPClient()
    formatted = tcp_client._format_command(command, parameters)
    
    # Should end with \r
    assert formatted.endswith('\r')
    
    # Should start with command
    assert formatted.startswith(command)
    
    # Should contain all parameters
    for param in parameters:
        assert param in formatted
    
    # Should be space-separated
    parts = formatted.rstrip('\r').split(' ')
    assert parts[0] == command
    assert parts[1:] == parameters
```

### Unit Testing Strategy

**Framework**: pytest with pytest-asyncio for async tests

**Coverage Areas**:
1. **Endpoint Tests**: Test each endpoint with specific valid inputs
2. **Edge Cases**: Empty parameters, special characters, boundary values
3. **Error Conditions**: Connection failures, timeouts, invalid devices
4. **Mock Mode**: Verify mock responses match expected format
5. **Configuration**: Test with various environment variable combinations

**Example Unit Test**:

```python
import pytest
from fastapi.testclient import TestClient
from app.main import app

client = TestClient(app)

def test_health_endpoint_returns_200():
    """Test that health endpoint returns 200 OK."""
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json()["status"] == "healthy"

@pytest.mark.asyncio
async def test_execute_command_with_valid_request():
    """Test command execution with valid request."""
    request_data = {
        "device_id": "device-001",
        "command": "READ_SENSOR",
        "parameters": ["temperature"]
    }
    response = client.post("/device/execute", json=request_data)
    assert response.status_code == 200
    assert response.json()["success"] is True

def test_rate_limiting_enforced():
    """Test that rate limiting rejects excess requests."""
    # Make 101 requests
    for i in range(101):
        response = client.post("/device/execute", json={
            "device_id": "device-001",
            "command": "TEST",
            "parameters": []
        })
    
    # 101st request should be rate limited
    assert response.status_code == 429
    assert "Retry-After" in response.headers
```

### Integration Testing

**Scope**: Test complete request-response flows

**Test Cases**:
1. End-to-end command execution in mock mode
2. End-to-end command execution with real TCP (using test server)
3. Rate limiting across multiple endpoints
4. Error handling and logging integration
5. Configuration changes affecting behavior

### Test Organization

```
tests/
├── unit/
│   ├── test_endpoints.py
│   ├── test_tcp_client.py
│   ├── test_device_service.py
│   ├── test_models.py
│   └── test_config.py
├── property/
│   ├── test_command_format_properties.py
│   ├── test_response_format_properties.py
│   ├── test_validation_properties.py
│   └── test_rate_limit_properties.py
├── integration/
│   ├── test_end_to_end.py
│   └── test_mock_mode.py
└── conftest.py
```

### Test Fixtures

```python
# conftest.py
import pytest
from app.main import app
from app.config import Config

@pytest.fixture
def test_config():
    """Provides test configuration."""
    return Config(
        use_mock=True,
        tcp_timeout=5,
        rate_limit="100/minute",
        log_level="DEBUG"
    )

@pytest.fixture
def test_client():
    """Provides FastAPI test client."""
    from fastapi.testclient import TestClient
    return TestClient(app)

@pytest.fixture
async def tcp_test_server():
    """Provides a mock TCP server for testing."""
    # Implementation of test TCP server
    pass
```

### Continuous Integration

**CI Pipeline**:
1. Run unit tests
2. Run property tests (100 iterations minimum)
3. Run integration tests
4. Generate coverage report (target: >80%)
5. Run linting (black, flake8, mypy)
6. Build Docker image
7. Run security scan (bandit)

**Test Execution**:
```bash
# Run all tests
pytest

# Run only unit tests
pytest tests/unit/

# Run only property tests
pytest tests/property/ -m property_test

# Run with coverage
pytest --cov=app --cov-report=html

# Run specific property test with verbose output
pytest tests/property/test_command_format_properties.py -v -s
```
