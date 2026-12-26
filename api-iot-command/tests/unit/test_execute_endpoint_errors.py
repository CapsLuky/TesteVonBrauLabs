"""
Unit tests for error handling in the /device/execute endpoint.

Tests all error scenarios including connection failures, timeouts,
validation errors, and unexpected exceptions.

Validates: Requirements 5.2, 10.4, 10.5
"""

import pytest
import asyncio
from unittest.mock import AsyncMock, patch
from fastapi.testclient import TestClient
from pydantic import ValidationError

from app.main import app
from app.models.request import CommandRequest


class TestExecuteEndpointErrorHandling:
    """Tests for error handling in the execute endpoint."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_connection_error_returns_503(self, client):
        """
        Test that ConnectionError returns HTTP 503 with standardized error format.
        
        Validates: Requirements 5.2, 10.4
        """
        # Mock get_device_service to return a service that raises ConnectionError
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = ConnectionError("Failed to connect to device sensor-temp-01")
        
        with patch('app.main.DeviceService', return_value=mock_service):
            # Send request
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response
            assert response.status_code == 503
            data = response.json()
            
            # Verify standardized error format
            assert "success" in data
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "CONNECTION_FAILED"
            assert "Failed to connect" in data["error"]["message"]
    
    def test_timeout_error_returns_504(self, client):
        """
        Test that TimeoutError returns HTTP 504 with standardized error format.
        
        Validates: Requirements 5.2, 10.5
        """
        # Mock get_device_service to return a service that raises TimeoutError
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = asyncio.TimeoutError()
        
        with patch('app.main.DeviceService', return_value=mock_service):
            # Send request
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response
            assert response.status_code == 504
            data = response.json()
            
            # Verify standardized error format
            assert "success" in data
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "DEVICE_TIMEOUT"
            assert "timed out" in data["error"]["message"].lower() or "timeout" in data["error"]["message"].lower()
    
    def test_validation_error_returns_422(self, client):
        """
        Test that invalid request returns HTTP 422 with validation errors.
        
        This is handled automatically by FastAPI/Pydantic.
        
        Validates: Requirements 5.2
        """
        # Send request with invalid device_id (contains @)
        response = client.post(
            "/device/execute",
            json={
                "device_id": "device@001",  # Invalid character
                "command": "READ_TEMP",
                "parameters": {"unit":"celsius"}
            }
        )
        
        # Verify response
        assert response.status_code == 422
        data = response.json()
        
        # FastAPI returns validation errors in "detail" field
        assert "detail" in data
        assert isinstance(data["detail"], list)
        assert len(data["detail"]) > 0
    
    def test_validation_error_missing_required_field(self, client):
        """
        Test that missing required field returns HTTP 422.
        
        Validates: Requirements 5.2
        """
        # Send request without device_id
        response = client.post(
            "/device/execute",
            json={
                "command": "READ_TEMP",
                "parameters": {"unit":"celsius"}
            }
        )
        
        # Verify response
        assert response.status_code == 422
        data = response.json()
        assert "detail" in data
    
    def test_validation_error_wrong_type(self, client):
        """
        Test that wrong parameter type returns HTTP 422.
        
        Validates: Requirements 5.2
        """
        # Send request with parameters as string instead of list
        response = client.post(
            "/device/execute",
            json={
                "device_id": "sensor-temp-01",
                "command": "READ_TEMP",
                "parameters": "temperature"  # Should be a list
            }
        )
        
        # Verify response
        assert response.status_code == 422
        data = response.json()
        assert "detail" in data
    
    def test_unexpected_exception_returns_500(self, client):
        """
        Test that unexpected exception returns HTTP 500 with standardized error format.
        
        Validates: Requirements 5.2
        """
        # Mock get_device_service to return a service that raises RuntimeError
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = RuntimeError("Unexpected error occurred")
        
        with patch('app.main.DeviceService', return_value=mock_service):
            # Send request
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response
            assert response.status_code == 500
            data = response.json()
            
            # Verify standardized error format
            assert "success" in data
            assert data["success"] is False
            assert "error" in data
            assert data["error"]["code"] == "INTERNAL_ERROR"
            assert "unexpected error" in data["error"]["message"].lower()
    
    def test_error_response_format_consistency(self, client):
        """
        Test that all error responses follow the standardized format.
        
        Validates: Requirements 5.2
        """
        # Mock get_device_service to return a service that raises ConnectionError
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = ConnectionError("Connection failed")
        
        with patch('app.main.DeviceService', return_value=mock_service):
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "GET_STATUS",
                    "parameters": {}
                }
            )
            
            data = response.json()
            assert "success" in data
            assert "error" in data
            assert "code" in data["error"]
            assert "message" in data["error"]
            assert isinstance(data["success"], bool)
            assert isinstance(data["error"]["code"], str)
            assert isinstance(data["error"]["message"], str)
    
    def test_connection_error_with_different_messages(self, client):
        """
        Test that ConnectionError preserves the original error message.
        
        Validates: Requirements 5.2, 10.4
        """
        error_messages = [
            "Connection refused",
            "Host unreachable",
            "Network timeout",
            "Device not found"
        ]
        
        for error_msg in error_messages:
            mock_service = AsyncMock()
            mock_service.execute_command.side_effect = ConnectionError(error_msg)
            
            with patch('app.main.DeviceService', return_value=mock_service):
                response = client.post(
                    "/device/execute",
                    json={
                        "device_id": "sensor-temp-01",
                        "command": "GET_STATUS",
                        "parameters": {}
                    }
                )
                
                assert response.status_code == 503
                data = response.json()
                assert error_msg in data["error"]["message"]
    
    def test_multiple_validation_errors(self, client):
        """
        Test that multiple validation errors are reported.
        
        Validates: Requirements 5.2
        """
        # Send request with multiple invalid fields
        response = client.post(
            "/device/execute",
            json={
                "device_id": "",  # Empty string (invalid)
                "command": "",    # Empty string (invalid)
                "parameters": "not-a-list"  # Wrong type
            }
        )
        
        # Verify response
        assert response.status_code == 422
        data = response.json()
        assert "detail" in data
        # Should have multiple validation errors
        assert isinstance(data["detail"], list)
        assert len(data["detail"]) >= 2  # At least 2 validation errors


class TestExecuteEndpointErrorLogging:
    """Tests for error logging in the execute endpoint."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_connection_error_is_logged(self, client, caplog):
        """
        Test that ConnectionError is logged with appropriate context.
        
        Validates: Requirements 5.3
        """
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = ConnectionError("Connection failed")
        
        with patch('app.main.DeviceService', return_value=mock_service):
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
    
    def test_timeout_error_is_logged(self, client, caplog):
        """
        Test that TimeoutError is logged with appropriate context.
        
        Validates: Requirements 5.3
        """
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = asyncio.TimeoutError()
        
        with patch('app.main.DeviceService', return_value=mock_service):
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
    
    def test_unexpected_error_is_logged_with_traceback(self, client, caplog):
        """
        Test that unexpected errors are logged with full stack trace.
        
        Validates: Requirements 5.5
        """
        mock_service = AsyncMock()
        mock_service.execute_command.side_effect = RuntimeError("Unexpected error")
        
        with patch('app.main.DeviceService', return_value=mock_service):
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


class TestExecuteEndpointSuccessScenarios:
    """Tests for successful execution scenarios to ensure error handling doesn't break normal flow."""
    
    @pytest.fixture
    def client(self):
        """Provides FastAPI test client."""
        return TestClient(app, raise_server_exceptions=False)
    
    def test_successful_execution_returns_200(self, client):
        """
        Test that successful command execution returns HTTP 200.
        
        Validates: Requirements 10.3
        """
        # Mock get_device_service to return a service with successful result
        mock_service = AsyncMock()
        mock_service.execute_command.return_value = {
            "temperature": 25.5,
            "execution_time_ms": 150
        }
        
        with patch('app.main.DeviceService', return_value=mock_service):
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"}
                }
            )
            
            # Verify response
            assert response.status_code == 200
            data = response.json()
            assert data["success"] is True
            assert "data" in data
            assert data["data"]["temperature"] == 25.5
            assert data["execution_time_ms"] == 150
    
    def test_successful_execution_with_empty_parameters(self, client):
        """
        Test that successful execution works with empty parameters.
        
        Validates: Requirements 10.3
        """
        mock_service = AsyncMock()
        mock_service.execute_command.return_value = {
            "status": "ok",
            "execution_time_ms": 100
        }
        
        with patch('app.main.DeviceService', return_value=mock_service):
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "GET_STATUS",
                    "parameters": {}
                }
            )
            
            assert response.status_code == 200
            data = response.json()
            assert data["success"] is True
    
    def test_client_host_and_port_are_ignored(self, client):
        """
        Verify client destinations are ignored.
        
        Validates: Requirements 10.1, 10.2 (device registry fallback)
        """
        mock_service = AsyncMock()
        mock_service.execute_command.return_value = {
            "temperature": 22.5,
            "execution_time_ms": 120
        }
        
        with patch('app.main.DeviceService', return_value=mock_service):
            response = client.post(
                "/device/execute",
                json={
                    "device_id": "sensor-temp-01",
                    "command": "READ_TEMP",
                    "parameters": {"unit":"celsius"},
                    "host": "192.168.1.200",
                    "port": 8080
                }
            )
            
            # Verify response
            assert response.status_code == 200
            data = response.json()
            assert data["success"] is True
            assert data["data"]["temperature"] == 22.5
            
            # Verify that host/port were stripped before calling the service
            mock_service.execute_command.assert_called_once()
            call_kwargs = mock_service.execute_command.call_args.kwargs
            assert call_kwargs["host"] is None
            assert call_kwargs["port"] is None
