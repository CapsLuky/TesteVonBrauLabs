"""
Unit tests for response models.

Tests validation logic for HealthResponse, CommandResponse, ValidationResponse, and ErrorDetail models.
"""

import pytest
from pydantic import ValidationError
from app.models.response import (
    HealthResponse,
    ErrorDetail,
    CommandResponse,
    ValidationResponse
)


class TestHealthResponse:
    """Tests for HealthResponse model."""
    
    def test_valid_health_response(self):
        """Test that valid health response is accepted."""
        response = HealthResponse(
            service="device-agent-api",
            version="1.0.0",
            status="healthy",
            uptime_seconds=3600,
            mock_mode=True
        )
        
        assert response.service == "device-agent-api"
        assert response.version == "1.0.0"
        assert response.status == "healthy"
        assert response.uptime_seconds == 3600
        assert response.mock_mode is True
    
    def test_health_response_default_status(self):
        """Test that status defaults to 'healthy'."""
        response = HealthResponse(
            service="device-agent-api",
            version="1.0.0",
            uptime_seconds=100,
            mock_mode=False
        )
        
        assert response.status == "healthy"
    
    def test_health_response_zero_uptime(self):
        """Test that zero uptime is valid."""
        response = HealthResponse(
            service="device-agent-api",
            version="1.0.0",
            uptime_seconds=0,
            mock_mode=True
        )
        
        assert response.uptime_seconds == 0
    
    def test_health_response_mock_mode_false(self):
        """Test that mock_mode can be false."""
        response = HealthResponse(
            service="device-agent-api",
            version="1.0.0",
            uptime_seconds=100,
            mock_mode=False
        )
        
        assert response.mock_mode is False
    
    def test_health_response_negative_uptime(self):
        """Test that negative uptime is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                version="1.0.0",
                uptime_seconds=-1,
                mock_mode=True
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("uptime_seconds",)
        assert "greater_than_equal" in str(errors[0]["type"])
    
    def test_health_response_missing_service(self):
        """Test that missing service is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                version="1.0.0",
                uptime_seconds=100,
                mock_mode=True
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("service",)
        assert "missing" in str(errors[0]["type"])
    
    def test_health_response_missing_version(self):
        """Test that missing version is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                uptime_seconds=100,
                mock_mode=True
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("version",)
        assert "missing" in str(errors[0]["type"])
    
    def test_health_response_missing_uptime(self):
        """Test that missing uptime_seconds is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                version="1.0.0",
                mock_mode=True
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("uptime_seconds",)
        assert "missing" in str(errors[0]["type"])
    
    def test_health_response_missing_mock_mode(self):
        """Test that missing mock_mode is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                version="1.0.0",
                uptime_seconds=100
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("mock_mode",)
        assert "missing" in str(errors[0]["type"])
    
    def test_health_response_uptime_wrong_type(self):
        """Test that uptime_seconds with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                version="1.0.0",
                uptime_seconds="not-a-number",
                mock_mode=True
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("uptime_seconds",)
    
    def test_health_response_mock_mode_wrong_type(self):
        """Test that mock_mode with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            HealthResponse(
                service="device-agent-api",
                version="1.0.0",
                uptime_seconds=100,
                mock_mode="not-a-boolean"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("mock_mode",)


class TestErrorDetail:
    """Tests for ErrorDetail model."""
    
    def test_valid_error_detail(self):
        """Test that valid error detail is accepted."""
        error = ErrorDetail(
            code="CONNECTION_FAILED",
            message="Failed to connect to device device-001"
        )
        
        assert error.code == "CONNECTION_FAILED"
        assert error.message == "Failed to connect to device device-001"
    
    def test_error_detail_with_empty_message(self):
        """Test that error detail with empty message is accepted."""
        error = ErrorDetail(
            code="UNKNOWN_ERROR",
            message=""
        )
        
        assert error.code == "UNKNOWN_ERROR"
        assert error.message == ""
    
    def test_error_detail_missing_code(self):
        """Test that missing code is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ErrorDetail(message="Some error message")
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("code",)
        assert "missing" in str(errors[0]["type"])
    
    def test_error_detail_missing_message(self):
        """Test that missing message is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ErrorDetail(code="ERROR_CODE")
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("message",)
        assert "missing" in str(errors[0]["type"])


class TestCommandResponse:
    """Tests for CommandResponse model."""
    
    def test_valid_command_response_success(self):
        """Test that valid successful command response is accepted."""
        response = CommandResponse(
            success=True,
            data={"temperature": 25.5, "humidity": 60.2},
            execution_time_ms=150
        )
        
        assert response.success is True
        assert response.data == {"temperature": 25.5, "humidity": 60.2}
        assert response.error is None
        assert response.execution_time_ms == 150
    
    def test_valid_command_response_failure(self):
        """Test that valid failed command response is accepted."""
        error = ErrorDetail(
            code="CONNECTION_FAILED",
            message="Failed to connect to device"
        )
        response = CommandResponse(
            success=False,
            error=error
        )
        
        assert response.success is False
        assert response.data is None
        assert response.error.code == "CONNECTION_FAILED"
        assert response.error.message == "Failed to connect to device"
        assert response.execution_time_ms is None
    
    def test_command_response_success_without_data(self):
        """Test that successful response without data is accepted."""
        response = CommandResponse(
            success=True,
            execution_time_ms=100
        )
        
        assert response.success is True
        assert response.data is None
        assert response.execution_time_ms == 100
    
    def test_command_response_with_empty_data(self):
        """Test that response with empty data dict is accepted."""
        response = CommandResponse(
            success=True,
            data={},
            execution_time_ms=50
        )
        
        assert response.success is True
        assert response.data == {}
        assert response.execution_time_ms == 50
    
    def test_command_response_zero_execution_time(self):
        """Test that zero execution time is valid."""
        response = CommandResponse(
            success=True,
            data={"status": "ok"},
            execution_time_ms=0
        )
        
        assert response.execution_time_ms == 0
    
    def test_command_response_negative_execution_time(self):
        """Test that negative execution time is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandResponse(
                success=True,
                data={"status": "ok"},
                execution_time_ms=-1
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("execution_time_ms",)
        assert "greater_than_equal" in str(errors[0]["type"])
    
    def test_command_response_missing_success(self):
        """Test that missing success is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandResponse(
                data={"status": "ok"},
                execution_time_ms=100
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("success",)
        assert "missing" in str(errors[0]["type"])
    
    def test_command_response_success_wrong_type(self):
        """Test that success with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandResponse(
                success="not-a-boolean",
                data={"status": "ok"}
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("success",)
    
    def test_command_response_data_wrong_type(self):
        """Test that data with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandResponse(
                success=True,
                data="not-a-dict",
                execution_time_ms=100
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("data",)
    
    def test_command_response_execution_time_wrong_type(self):
        """Test that execution_time_ms with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandResponse(
                success=True,
                data={"status": "ok"},
                execution_time_ms="not-a-number"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("execution_time_ms",)
    
    def test_command_response_with_nested_data(self):
        """Test that response with nested data structures is accepted."""
        response = CommandResponse(
            success=True,
            data={
                "sensors": [
                    {"id": "sensor-1", "value": 25.5},
                    {"id": "sensor-2", "value": 60.2}
                ],
                "metadata": {
                    "timestamp": "2024-01-15T10:30:00Z",
                    "device_type": "temperature_sensor"
                }
            },
            execution_time_ms=200
        )
        
        assert response.success is True
        assert len(response.data["sensors"]) == 2
        assert response.data["metadata"]["device_type"] == "temperature_sensor"


class TestValidationResponse:
    """Tests for ValidationResponse model."""
    
    def test_valid_validation_response_success(self):
        """Test that valid successful validation response is accepted."""
        response = ValidationResponse(
            device_id="device-001",
            connected=True,
            response_time_ms=45
        )
        
        assert response.device_id == "device-001"
        assert response.connected is True
        assert response.response_time_ms == 45
        assert response.error is None
    
    def test_valid_validation_response_failure(self):
        """Test that valid failed validation response is accepted."""
        response = ValidationResponse(
            device_id="device-001",
            connected=False,
            error="Connection timeout"
        )
        
        assert response.device_id == "device-001"
        assert response.connected is False
        assert response.response_time_ms is None
        assert response.error == "Connection timeout"
    
    def test_validation_response_connected_without_response_time(self):
        """Test that connected response without response_time_ms is accepted."""
        response = ValidationResponse(
            device_id="device-001",
            connected=True
        )
        
        assert response.device_id == "device-001"
        assert response.connected is True
        assert response.response_time_ms is None
    
    def test_validation_response_zero_response_time(self):
        """Test that zero response time is valid."""
        response = ValidationResponse(
            device_id="device-001",
            connected=True,
            response_time_ms=0
        )
        
        assert response.response_time_ms == 0
    
    def test_validation_response_negative_response_time(self):
        """Test that negative response time is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationResponse(
                device_id="device-001",
                connected=True,
                response_time_ms=-1
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("response_time_ms",)
        assert "greater_than_equal" in str(errors[0]["type"])
    
    def test_validation_response_missing_device_id(self):
        """Test that missing device_id is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationResponse(
                connected=True,
                response_time_ms=45
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("device_id",)
        assert "missing" in str(errors[0]["type"])
    
    def test_validation_response_missing_connected(self):
        """Test that missing connected is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationResponse(
                device_id="device-001",
                response_time_ms=45
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("connected",)
        assert "missing" in str(errors[0]["type"])
    
    def test_validation_response_connected_wrong_type(self):
        """Test that connected with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationResponse(
                device_id="device-001",
                connected="not-a-boolean"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("connected",)
    
    def test_validation_response_response_time_wrong_type(self):
        """Test that response_time_ms with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationResponse(
                device_id="device-001",
                connected=True,
                response_time_ms="not-a-number"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("response_time_ms",)
    
    def test_validation_response_with_empty_error(self):
        """Test that response with empty error string is accepted."""
        response = ValidationResponse(
            device_id="device-001",
            connected=False,
            error=""
        )
        
        assert response.device_id == "device-001"
        assert response.connected is False
        assert response.error == ""
    
    def test_validation_response_both_response_time_and_error(self):
        """Test that response can have both response_time_ms and error."""
        response = ValidationResponse(
            device_id="device-001",
            connected=False,
            response_time_ms=100,
            error="Connection refused after 100ms"
        )
        
        assert response.device_id == "device-001"
        assert response.connected is False
        assert response.response_time_ms == 100
        assert response.error == "Connection refused after 100ms"
