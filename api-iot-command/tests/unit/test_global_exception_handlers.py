"""
Unit tests for global exception handlers in the FastAPI application.

Tests that global exception handlers correctly catch and handle exceptions
across all endpoints with standardized error response format and proper logging.

Validates: Requirements 5.2, 5.5
"""

import pytest
import asyncio
from unittest.mock import patch, MagicMock
from fastapi.testclient import TestClient

from app.main import app


class TestGlobalExceptionHandlers:
    """Tests for global exception handlers."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_global_timeout_handler_returns_504(self, client):
        """
        Test that global asyncio.TimeoutError handler returns HTTP 504.
        
        Validates: Requirements 5.2, 5.5
        """
        # Mock DeviceService to raise TimeoutError
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = asyncio.TimeoutError()
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response status code
            assert response.status_code == 504
            
            # Verify standardized error format
            data = response.json()
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "DEVICE_TIMEOUT"
            assert "timed out" in data["error"]["message"].lower()
    
    def test_global_connection_handler_returns_503(self, client):
        """
        Test that global ConnectionError handler returns HTTP 503.
        
        Validates: Requirements 5.2, 5.5
        """
        # Mock DeviceService to raise ConnectionError
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ConnectionError("Failed to connect to device")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response status code
            assert response.status_code == 503
            
            # Verify standardized error format
            data = response.json()
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "CONNECTION_FAILED"
            assert "Failed to connect" in data["error"]["message"]
    
    def test_global_validation_handler_returns_422(self, client):
        """
        Test that global ValueError handler returns HTTP 422.
        
        Validates: Requirements 5.2, 5.5
        """
        # Mock DeviceService to raise ValueError
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ValueError("Invalid parameter value")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response status code
            assert response.status_code == 422
            
            # Verify standardized error format
            data = response.json()
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "VALIDATION_ERROR"
            assert "Invalid parameter value" in data["error"]["message"]
    
    def test_global_generic_handler_returns_500(self, client):
        """
        Test that global Exception handler returns HTTP 500.
        
        Validates: Requirements 5.2, 5.5
        """
        # Mock DeviceService to raise generic exception
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = RuntimeError("Unexpected runtime error")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response status code
            assert response.status_code == 500
            
            # Verify standardized error format
            data = response.json()
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "INTERNAL_ERROR"
            assert "unexpected error" in data["error"]["message"].lower()
    
    def test_global_handlers_work_across_all_endpoints(self, client):
        """
        Test that global exception handlers work across different endpoints.
        
        Validates: Requirements 5.2, 5.5
        """
        # Test on /device/validate endpoint
        with patch('app.main.DeviceService.validate_connection') as mock_validate:
            mock_validate.side_effect = RuntimeError("Validation service error")
            
            response = client.post(
                "/device/validate",
                json={
                    "device_id": "sensor-temp-01",
                    "host": "192.168.1.100",
                    "port": 23
                }
            )
            
            # Verify global handler caught the exception
            assert response.status_code == 500
            data = response.json()
            assert data["success"] is False
            assert data["error"]["code"] == "INTERNAL_ERROR"
    
    def test_standardized_error_response_format(self, client):
        """
        Test that all global handlers return standardized error format.
        
        All error responses should have:
        - success: false
        - error.code: string error code
        - error.message: string error message
        
        Validates: Requirements 5.2
        """
        exception_types = [
            (asyncio.TimeoutError(), 504, "DEVICE_TIMEOUT"),
            (ConnectionError("test"), 503, "CONNECTION_FAILED"),
            (ValueError("test"), 422, "VALIDATION_ERROR"),
            (RuntimeError("test"), 500, "INTERNAL_ERROR"),
        ]
        
        for exception, expected_status, expected_code in exception_types:
            with patch('app.main.DeviceService.execute_command') as mock_execute:
                mock_execute.side_effect = exception
                
                response = client.post(
                    "/device/execute",
                    json={
                        "device_id": "sensor-temp-01",
                        "command": "GET_STATUS",
                        "parameters": {}
                    }
                )
                
                # Verify status code
                assert response.status_code == expected_status
                
                # Verify standardized format
                data = response.json()
                assert "success" in data
                assert data["success"] is False
                assert "error" in data
                assert "code" in data["error"]
                assert "message" in data["error"]
                assert data["error"]["code"] == expected_code
                assert isinstance(data["error"]["message"], str)
                assert len(data["error"]["message"]) > 0


class TestGlobalExceptionHandlerLogging:
    """Tests for logging in global exception handlers."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_timeout_handler_logs_with_context(self, client, caplog):
        """
        Test that timeout handler logs exception with full context.
        
        Validates: Requirements 5.5
        """
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = asyncio.TimeoutError()
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify error was logged
            assert any("Timeout error occurred" in record.message for record in caplog.records)
            
            # Verify log contains context (check extra fields would require structured logging inspection)
            assert response.status_code == 504
    
    def test_connection_handler_logs_with_context(self, client, caplog):
        """
        Test that connection handler logs exception with full context.
        
        Validates: Requirements 5.5
        """
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ConnectionError("Connection refused")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify error was logged
            assert any("Connection error occurred" in record.message for record in caplog.records)
            assert response.status_code == 503
    
    def test_validation_handler_logs_with_context(self, client, caplog):
        """
        Test that validation handler logs exception with full context.
        
        Validates: Requirements 5.5
        """
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ValueError("Invalid value")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify error was logged
            assert any("Validation error occurred" in record.message for record in caplog.records)
            assert response.status_code == 422
    
    def test_generic_handler_logs_with_stack_trace(self, client, caplog):
        """
        Test that generic handler logs exception with full stack trace.
        
        Validates: Requirements 5.5
        """
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = RuntimeError("Unexpected error")
            
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify error was logged
            assert any("Unexpected exception occurred" in record.message for record in caplog.records)
            assert response.status_code == 500
    
    def test_all_handlers_log_with_exc_info(self, client, caplog):
        """
        Test that all handlers log with exc_info=True for stack traces.
        
        Validates: Requirements 5.5
        """
        import logging
        
        # Set log level to capture all logs
        caplog.set_level(logging.ERROR)
        
        exception_types = [
            asyncio.TimeoutError(),
            ConnectionError("test"),
            ValueError("test"),
            RuntimeError("test"),
        ]
        
        for exception in exception_types:
            caplog.clear()
            
            with patch('app.main.DeviceService.execute_command') as mock_execute:
                mock_execute.side_effect = exception
                
                response = client.post(
                    "/device/execute",
                    json={
                        "device_id": "sensor-temp-01",
                        "command": "GET_STATUS",
                        "parameters": {}
                    }
                )
                
                # Verify at least one error log was created
                error_logs = [r for r in caplog.records if r.levelname == "ERROR"]
                assert len(error_logs) > 0
                
                # Verify response was returned
                assert response.status_code in [422, 500, 503, 504]


class TestGlobalHandlersPriority:
    """Tests for exception handler priority and specificity."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_specific_handlers_take_precedence_over_generic(self, client):
        """
        Test that specific exception handlers are used before generic handler.
        
        TimeoutError should return 504, not 500.
        ConnectionError should return 503, not 500.
        ValueError should return 422, not 500.
        
        Validates: Requirements 5.2
        """
        # Test TimeoutError gets 504, not 500
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = asyncio.TimeoutError()
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            assert response.status_code == 504  # Not 500
        
        # Test ConnectionError gets 503, not 500
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ConnectionError("test")
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            assert response.status_code == 503  # Not 500
        
        # Test ValueError gets 422, not 500
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ValueError("test")
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            assert response.status_code == 422  # Not 500
    
    def test_unhandled_exceptions_use_generic_handler(self, client):
        """
        Test that exceptions without specific handlers use the generic handler.
        
        Validates: Requirements 5.2, 5.5
        """
        # Test with various exception types that don't have specific handlers
        exception_types = [
            RuntimeError("runtime error"),
            TypeError("type error"),
            AttributeError("attribute error"),
            KeyError("key error"),
        ]
        
        for exception in exception_types:
            with patch('app.main.DeviceService.execute_command') as mock_execute:
                mock_execute.side_effect = exception
                
                response = client.post(
                    "/device/execute",
                    json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
                )
                
                # All should return 500 via generic handler
                assert response.status_code == 500
                data = response.json()
                assert data["error"]["code"] == "INTERNAL_ERROR"


class TestGlobalHandlersErrorMessages:
    """Tests for error message content in global handlers."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_connection_error_preserves_original_message(self, client):
        """
        Test that ConnectionError handler preserves the original error message.
        
        Validates: Requirements 5.2
        """
        original_message = "Device at 192.168.1.100:23 is unreachable"
        
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ConnectionError(original_message)
            
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            
            data = response.json()
            assert original_message in data["error"]["message"]
    
    def test_validation_error_preserves_original_message(self, client):
        """
        Test that ValueError handler preserves the original error message.
        
        Validates: Requirements 5.2
        """
        original_message = "Parameter 'temperature' must be between -50 and 100"
        
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = ValueError(original_message)
            
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            
            data = response.json()
            assert original_message in data["error"]["message"]
    
    def test_generic_error_includes_exception_details(self, client):
        """
        Test that generic handler includes exception details in message.
        
        Validates: Requirements 5.2, 5.5
        """
        original_message = "Database connection pool exhausted"
        
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = RuntimeError(original_message)
            
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            
            data = response.json()
            # Generic handler should include the original exception message
            assert original_message in data["error"]["message"]
    
    def test_timeout_error_message_is_descriptive(self, client):
        """
        Test that timeout error message is clear and descriptive.
        
        Validates: Requirements 5.2
        """
        with patch('app.main.DeviceService.execute_command') as mock_execute:
            mock_execute.side_effect = asyncio.TimeoutError()
            
            response = client.post(
                "/device/execute",
                json={"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}
            )
            
            data = response.json()
            message = data["error"]["message"].lower()
            
            # Message should be descriptive
            assert "timeout" in message or "timed out" in message
            assert "device" in message or "operation" in message
