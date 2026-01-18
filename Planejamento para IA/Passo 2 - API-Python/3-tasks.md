# Implementation Plan: Python Device Agent API

## Overview

Este plano de implementação detalha as etapas para construir a API Python FastAPI que atua como Device Agent para comunicação com dispositivos IoT. A implementação seguirá uma abordagem incremental, começando pela estrutura base, depois implementando o modo mock, e finalmente adicionando comunicação TCP real. Cada etapa inclui testes para validação imediata.

## Tasks

- [x] 1. Setup project structure and core configuration
  - Create directory structure (app/, tests/, etc.)
  - Setup requirements.txt with FastAPI, Pydantic, uvicorn, pytest, hypothesis
  - Implement configuration management with Pydantic Settings (app/config.py)
  - Setup structured JSON logging (app/utils/logger.py)
  - Create .env.example with all configuration variables
  - _Requirements: 7.1, 7.2, 7.3, 5.1_

- [ ]* 1.1 Write property test for configuration validation
  - **Property 14: Configuration Validation at Startup**
  - **Validates: Requirements 7.5**

- [ ] 2. Implement Pydantic data models
  - [x] 2.1 Create request models (app/models/request.py)
    - Implement CommandRequest with device_id, command, parameters
    - Implement ValidationRequest with device_id, host, port
    - Add field validators for device_id and command format
    - _Requirements: 4.1, 1.5_
  
  - [x] 2.2 Create response models (app/models/response.py)
    - Implement HealthResponse with service, version, status, uptime, mock_mode
    - Implement CommandResponse with success, data, error, execution_time_ms
    - Implement ValidationResponse with device_id, connected, response_time_ms, error
    - Implement ErrorDetail model with code and message
    - _Requirements: 4.2, 9.2, 9.3_
  
  - [ ]* 2.3 Write property test for request validation
    - **Property 2: Request Validation Rejection**
    - **Validates: Requirements 1.5, 4.3, 4.5**

- [ ] 3. Implement FastAPI application and health endpoint
  - [x] 3.1 Create FastAPI app with basic configuration (app/main.py)
    - Initialize FastAPI with title, version, description
    - Setup CORS middleware
    - Configure structured logging
    - Track application start time for uptime calculation
    - _Requirements: 1.1, 5.1_
  
  - [x] 3.2 Implement /health endpoint
    - Return HealthResponse with all required fields
    - Calculate uptime from start time
    - Include mock_mode status from config
    - Ensure no external dependencies are called
    - _Requirements: 1.1, 9.1, 9.2, 9.3, 9.5_
  
  - [ ]* 3.3 Write unit tests for health endpoint
    - Test returns HTTP 200
    - Test response contains all required fields
    - Test uptime increases over time
    - _Requirements: 9.1, 9.2, 9.3_
  
  - [ ]* 3.4 Write property test for health endpoint
    - **Property 15: Health Check Response Completeness**
    - **Property 16: Health Check No External Dependencies**
    - **Validates: Requirements 9.2, 9.3, 9.5**

- [x] 4. Checkpoint - Verify basic application structure
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 5. Implement Mock Device Service
  - [x] 5.1 Create MockDeviceService class (app/services/device_service.py)
    - Implement execute_command method with simulated delay (100-500ms)
    - Generate mock responses based on command type
    - Implement validate_connection method returning success
    - Add 5% random failure simulation for testing error paths
    - _Requirements: 3.1, 3.2, 3.4, 3.5_
  
  - [x] 5.2 Create DeviceService orchestrator
    - Implement factory pattern to select Mock or Real implementation
    - Route requests based on USE_MOCK configuration
    - Add execution time measurement
    - Add structured logging for all operations
    - _Requirements: 3.1, 5.4_
  
  - [ ]* 5.3 Write property tests for mock mode
    - **Property 5: Mock Mode Isolation**
    - **Property 7: Mock Response Time Bounds**
    - **Property 8: Mock Response Format Consistency**
    - **Validates: Requirements 3.2, 3.4, 3.5**

- [ ] 6. Implement /device/execute endpoint
  - [x] 6.1 Create execute_command endpoint handler
    - Accept CommandRequest and validate with Pydantic
    - Call DeviceService.execute_command
    - Return CommandResponse with success, data, execution_time_ms
    - Handle exceptions and return appropriate HTTP status codes
    - Log request and response with structured logging
    - _Requirements: 1.2, 10.1, 10.2, 10.3, 5.4_
  
  - [x] 6.2 Implement error handling for execute endpoint
    - Handle ConnectionError → HTTP 503
    - Handle TimeoutError → HTTP 504
    - Handle ValidationError → HTTP 422
    - Handle unexpected exceptions → HTTP 500
    - Return standardized error response format
    - _Requirements: 5.2, 10.4, 10.5_
  
  - [ ]* 6.3 Write unit tests for execute endpoint
    - Test successful command execution
    - Test connection failure returns 503
    - Test timeout returns 504
    - Test invalid request returns 422
    - _Requirements: 10.1, 10.3, 10.4, 10.5_
  
  - [ ]* 6.4 Write property tests for execute endpoint
    - **Property 1: JSON Response Format Consistency**
    - **Property 10: Standardized Error Response Format**
    - **Property 18: Successful Command Response Format**
    - **Validates: Requirements 1.4, 5.2, 10.3**

- [ ] 7. Implement /device/validate endpoint
  - [x] 7.1 Create validate_connection endpoint handler
    - Accept ValidationRequest and validate with Pydantic
    - Call DeviceService.validate_connection with 5 second timeout
    - Return ValidationResponse with connected status and response_time_ms
    - Handle connection failures gracefully (return connected=false)
    - Log validation attempts
    - _Requirements: 1.3, 11.1, 11.2, 11.3, 11.4_
  
  - [ ]* 7.2 Write unit tests for validate endpoint
    - Test successful validation
    - Test failed validation returns connected=false
    - Test validation completes within 5 seconds
    - _Requirements: 11.1, 11.2, 11.3, 11.4_
  
  - [ ]* 7.3 Write property tests for validate endpoint
    - **Property 19: Connection Validation Timeout**
    - **Property 20: Connection Validation Response Consistency**
    - **Validates: Requirements 11.2, 11.3, 11.4**

- [x] 8. Checkpoint - Verify mock mode functionality
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 9. Implement TCP/Telnet client
  - [x] 9.1 Create TCPClient class (app/utils/tcp_client.py)
    - Implement async send_command using asyncio.open_connection
    - Format commands as "{command} {param1} ... {paramN}\r"
    - Read responses until "\r" terminator
    - Implement configurable timeout (default 30 seconds)
    - Ensure proper connection cleanup in finally block
    - _Requirements: 2.1, 2.2, 2.3, 2.4_
  
  - [x] 9.2 Implement test_connection method
    - Attempt TCP connection with 5 second timeout
    - Return True if connection succeeds
    - Return False if connection fails
    - Close connection immediately after test
    - _Requirements: 11.1, 11.5_
  
  - [ ]* 9.3 Write unit tests for TCPClient
    - Test command formatting with various parameters
    - Test response parsing with \r terminator
    - Test timeout handling
    - Test connection cleanup
    - _Requirements: 2.2, 2.3, 2.4, 2.5_
  
  - [ ]* 9.4 Write property tests for TCPClient
    - **Property 3: TCP Command Format Consistency**
    - **Property 4: TCP Response Terminator Handling**
    - **Property 21: Connection Validation Cleanup**
    - **Validates: Requirements 2.2, 2.3, 11.5**

- [ ] 10. Implement Real Device Service
  - [x] 10.1 Create RealDeviceService class (app/services/device_service.py)
    - Implement execute_command using TCPClient
    - Add device registry for device_id to host:port mapping
    - Parse device responses into structured data
    - Handle TCP errors and timeouts
    - Log all TCP operations
    - _Requirements: 3.3, 10.1, 10.2_
  
  - [x] 10.2 Implement device registry
    - Create simple in-memory device registry (dict)
    - Support device_id → (host, port) mapping
    - Provide fallback to use host/port from request if device not registered
    - _Requirements: 10.1_
  
  - [ ]* 10.3 Write integration tests for real device service
    - Setup mock TCP server for testing
    - Test command execution with real TCP
    - Test timeout handling
    - Test connection failure handling
    - _Requirements: 3.3, 10.1, 10.2_
  
  - [ ]* 10.4 Write property tests for production mode
    - **Property 6: Production Mode TCP Connection**
    - **Property 17: Command Execution Timeout Enforcement**
    - **Validates: Requirements 3.3, 10.2, 10.5**

- [ ] 11. Implement rate limiting
  - [x] 11.1 Add rate limiting middleware using slowapi
    - Configure 100 requests per minute per IP
    - Apply to /device/execute and /device/validate endpoints
    - Exclude /health endpoint from rate limiting
    - Return HTTP 429 with Retry-After header when exceeded
    - _Requirements: 6.1, 6.2, 6.5_
  
  - [ ]* 11.2 Write unit tests for rate limiting
    - Test 100 requests succeed
    - Test 101st request returns 429
    - Test Retry-After header is present
    - Test /health is not rate limited
    - Test rate limit resets after 1 minute
    - _Requirements: 6.1, 6.2, 6.4, 6.5_
  
  - [ ]* 11.3 Write property tests for rate limiting
    - **Property 11: Rate Limit Enforcement**
    - **Property 12: Rate Limit Reset**
    - **Property 13: Health Check Exemption from Rate Limiting**
    - **Validates: Requirements 6.1, 6.2, 6.4, 6.5**

- [ ] 12. Implement global exception handlers
  - [x] 12.1 Add exception handlers to FastAPI app
    - Handle asyncio.TimeoutError → HTTP 504
    - Handle ConnectionError → HTTP 503
    - Handle ValidationError → HTTP 422
    - Handle generic Exception → HTTP 500
    - Log all exceptions with full context and stack trace
    - Return standardized error response format
    - _Requirements: 5.2, 5.5_
  
  - [ ]* 12.2 Write unit tests for exception handlers
    - Test each exception type returns correct status code
    - Test error response format is standardized
    - Test exceptions are logged with stack trace
    - _Requirements: 5.2, 5.5_

- [x] 13. Checkpoint - Verify complete functionality
  - Ensure all tests pass, ask the user if questions arise.

- [ ] 14. Add Docker support
  - [x] 14.1 Create Dockerfile
    - Use Python 3.11 slim as base image
    - Copy requirements.txt and install dependencies
    - Copy application code
    - Expose port 8000
    - Set CMD to run uvicorn
    - _Requirements: 8.1, 8.3, 8.4_
  
  - [x] 14.2 Create docker-compose.yml
    - Define device-agent service
    - Mount .env file for environment variables
    - Expose port 8000
    - Add health check using /health endpoint
    - _Requirements: 8.2, 8.5_
  
  - [x] 14.3 Create .dockerignore
    - Exclude __pycache__, .pytest_cache, .env
    - Exclude tests/ directory from image

- [ ] 15. Add documentation and final touches
  - [x] 15.1 Create comprehensive README.md
    - Project overview and architecture
    - Installation instructions
    - Configuration guide (environment variables)
    - API endpoint documentation with examples
    - Docker deployment instructions
    - Development setup guide
    - Testing instructions
    - _Requirements: All_
  
  - [x] 15.2 Add API examples
    - Create examples/ directory with curl commands
    - Add example requests for each endpoint
    - Add example responses (success and error cases)
  
  - [x] 15.3 Add type hints and docstrings
    - Ensure all functions have type hints
    - Add comprehensive docstrings to all public methods
    - Run mypy for type checking

- [ ]* 16. Write end-to-end integration tests
  - Test complete flow: HTTP request → mock device → JSON response
  - Test complete flow: HTTP request → real TCP → JSON response
  - Test rate limiting across multiple requests
  - Test error handling and logging integration
  - Test configuration changes affecting behavior
  - _Requirements: 12.5_

- [ ]* 16.1 Write property test for concurrent requests
  - **Property 22: Concurrent Request Handling**
  - **Validates: Requirements 12.5**

- [x] 17. Final checkpoint - Complete system verification
  - Run all unit tests
  - Run all property tests (100 iterations minimum)
  - Run integration tests
  - Verify test coverage > 80%
  - Build Docker image successfully
  - Test Docker container startup
  - Verify OpenAPI documentation at /docs
  - Ensure all tests pass, ask the user if questions arise.

## Notes

- Tasks marked with `*` are optional and can be skipped for faster MVP
- Each task references specific requirements for traceability
- Checkpoints ensure incremental validation
- Property tests validate universal correctness properties with 100+ iterations
- Unit tests validate specific examples and edge cases
- Mock mode is implemented first to enable development without hardware
- Real TCP implementation is added after mock mode is working
- Rate limiting and error handling are added after core functionality works
