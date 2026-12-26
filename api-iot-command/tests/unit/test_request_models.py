"""
Unit tests for request models.

Tests validation logic for CommandRequest and ValidationRequest models.
"""

import pytest
from pydantic import ValidationError
from app.models.request import CommandRequest, ValidationRequest


class TestCommandRequest:
    """Tests for CommandRequest model."""
    
    def test_valid_command_request(self):
        """Test that valid command request is accepted."""
        request = CommandRequest(
            device_id="device-001",
            command="READ_SENSOR",
            parameters={'0': 'temperature', '1': 'humidity'}
        )
        
        assert request.device_id == "device-001"
        assert request.command == "READ_SENSOR"
        assert request.parameters == {'0': 'temperature', '1': 'humidity'}
    
    def test_command_request_without_parameters(self):
        """Test that command request without parameters defaults to empty list."""
        request = CommandRequest(
            device_id="device-001",
            command="STATUS"
        )
        
        assert request.device_id == "device-001"
        assert request.command == "STATUS"
        assert request.parameters == {}
    
    def test_command_uppercase_conversion(self):
        """Test that command is automatically converted to uppercase."""
        request = CommandRequest(
            device_id="device-001",
            command="read_sensor"
        )
        
        assert request.command == "READ_SENSOR"
    
    def test_device_id_with_hyphens(self):
        """Test that device_id with hyphens is valid."""
        request = CommandRequest(
            device_id="device-001-test",
            command="STATUS"
        )
        
        assert request.device_id == "device-001-test"
    
    def test_device_id_with_underscores(self):
        """Test that device_id with underscores is valid."""
        request = CommandRequest(
            device_id="device_001_test",
            command="STATUS"
        )
        
        assert request.device_id == "device_001_test"
    
    def test_device_id_alphanumeric(self):
        """Test that alphanumeric device_id is valid."""
        request = CommandRequest(
            device_id="device001",
            command="STATUS"
        )
        
        assert request.device_id == "device001"
    
    def test_command_with_underscores(self):
        """Test that command with underscores is valid."""
        request = CommandRequest(
            device_id="device-001",
            command="READ_SENSOR_DATA"
        )
        
        assert request.command == "READ_SENSOR_DATA"
    
    def test_device_id_invalid_special_characters(self):
        """Test that device_id with invalid special characters is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device@001",
                command="STATUS"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "device_id must contain only alphanumeric characters" in str(errors[0]["msg"])
    
    def test_device_id_with_spaces(self):
        """Test that device_id with spaces is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device 001",
                command="STATUS"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "device_id must contain only alphanumeric characters" in str(errors[0]["msg"])
    
    def test_command_invalid_special_characters(self):
        """Test that command with invalid special characters is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device-001",
                command="READ-SENSOR"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "command must contain only alphanumeric characters and underscores" in str(errors[0]["msg"])
    
    def test_command_with_spaces(self):
        """Test that command with spaces is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device-001",
                command="READ SENSOR"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "command must contain only alphanumeric characters and underscores" in str(errors[0]["msg"])
    
    def test_device_id_empty_string(self):
        """Test that empty device_id is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="",
                command="STATUS"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_short" in str(errors[0]["type"])
    
    def test_command_empty_string(self):
        """Test that empty command is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device-001",
                command=""
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_short" in str(errors[0]["type"])
    
    def test_device_id_too_long(self):
        """Test that device_id exceeding max length is rejected."""
        long_id = "a" * 101
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id=long_id,
                command="STATUS"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_long" in str(errors[0]["type"])
    
    def test_command_too_long(self):
        """Test that command exceeding max length is rejected."""
        long_command = "a" * 51
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device-001",
                command=long_command
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_long" in str(errors[0]["type"])
    
    def test_missing_device_id(self):
        """Test that missing device_id is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(command="STATUS")
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("device_id",)
        assert "missing" in str(errors[0]["type"])
    
    def test_missing_command(self):
        """Test that missing command is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(device_id="device-001")
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("command",)
        assert "missing" in str(errors[0]["type"])
    
    def test_parameters_wrong_type(self):
        """Test that parameters with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            CommandRequest(
                device_id="device-001",
                command="STATUS",
                parameters="not-a-list"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("parameters",)


class TestValidationRequest:
    """Tests for ValidationRequest model."""
    
    def test_valid_validation_request_with_host_port(self):
        """Test that valid validation request with host and port is accepted."""
        request = ValidationRequest(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        assert request.device_id == "device-001"
        assert request.host == "192.168.1.100"
        assert request.port == 23
    
    def test_validation_request_without_host_port(self):
        """Test that validation request without host/port is accepted."""
        request = ValidationRequest(
            device_id="device-001"
        )
        
        assert request.device_id == "device-001"
        assert request.host is None
        assert request.port is None
    
    def test_validation_request_with_only_host(self):
        """Test that validation request with only host is accepted."""
        request = ValidationRequest(
            device_id="device-001",
            host="192.168.1.100"
        )
        
        assert request.device_id == "device-001"
        assert request.host == "192.168.1.100"
        assert request.port is None
    
    def test_validation_request_with_only_port(self):
        """Test that validation request with only port is accepted."""
        request = ValidationRequest(
            device_id="device-001",
            port=23
        )
        
        assert request.device_id == "device-001"
        assert request.host is None
        assert request.port == 23
    
    def test_device_id_with_hyphens(self):
        """Test that device_id with hyphens is valid."""
        request = ValidationRequest(
            device_id="device-001-test"
        )
        
        assert request.device_id == "device-001-test"
    
    def test_device_id_with_underscores(self):
        """Test that device_id with underscores is valid."""
        request = ValidationRequest(
            device_id="device_001_test"
        )
        
        assert request.device_id == "device_001_test"
    
    def test_device_id_invalid_special_characters(self):
        """Test that device_id with invalid special characters is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(
                device_id="device@001"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "device_id must contain only alphanumeric characters" in str(errors[0]["msg"])
    
    def test_device_id_with_spaces(self):
        """Test that device_id with spaces is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(
                device_id="device 001"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "device_id must contain only alphanumeric characters" in str(errors[0]["msg"])
    
    def test_port_minimum_value(self):
        """Test that port 1 is valid."""
        request = ValidationRequest(
            device_id="device-001",
            port=1
        )
        
        assert request.port == 1
    
    def test_port_maximum_value(self):
        """Test that port 65535 is valid."""
        request = ValidationRequest(
            device_id="device-001",
            port=65535
        )
        
        assert request.port == 65535
    
    def test_port_below_minimum(self):
        """Test that port below 1 is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(
                device_id="device-001",
                port=0
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("port",)
        assert "greater_than_equal" in str(errors[0]["type"])
    
    def test_port_above_maximum(self):
        """Test that port above 65535 is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(
                device_id="device-001",
                port=65536
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("port",)
        assert "less_than_equal" in str(errors[0]["type"])
    
    def test_device_id_empty_string(self):
        """Test that empty device_id is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(device_id="")
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_short" in str(errors[0]["type"])
    
    def test_device_id_too_long(self):
        """Test that device_id exceeding max length is rejected."""
        long_id = "a" * 101
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(device_id=long_id)
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert "string_too_long" in str(errors[0]["type"])
    
    def test_missing_device_id(self):
        """Test that missing device_id is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(host="192.168.1.100", port=23)
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("device_id",)
        assert "missing" in str(errors[0]["type"])
    
    def test_port_wrong_type(self):
        """Test that port with wrong type is rejected."""
        with pytest.raises(ValidationError) as exc_info:
            ValidationRequest(
                device_id="device-001",
                port="not-a-number"
            )
        
        errors = exc_info.value.errors()
        assert len(errors) == 1
        assert errors[0]["loc"] == ("port",)
