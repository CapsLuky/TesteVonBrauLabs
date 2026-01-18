"""
Unit tests for RealDeviceService class.

Tests the real device service implementation including:
- Device registry management
- Command execution via TCP
- Connection validation
- Response parsing
- Error handling
"""

import pytest
import asyncio
from unittest.mock import AsyncMock, MagicMock, patch
from app.services.device_service import RealDeviceService


class TestRealDeviceService:
    """Test suite for RealDeviceService."""
    
    @pytest.fixture
    def service(self):
        """Create a RealDeviceService instance for testing."""
        return RealDeviceService(tcp_timeout=30)
    
    def test_initialization(self, service):
        """Test that RealDeviceService initializes correctly."""
        assert service.tcp_timeout == 30
        assert service.tcp_client is not None
        assert isinstance(service.device_registry, dict)
        assert len(service.device_registry) == 0
    
    def test_register_device(self, service):
        """Test device registration."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        assert "device-001" in service.device_registry
        assert service.device_registry["device-001"] == ("192.168.1.100", 23)
    
    def test_resolve_device_success(self, service):
        """Test successful device resolution."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        host, port = service._resolve_device("device-001")
        
        assert host == "192.168.1.100"
        assert port == 23
    
    def test_resolve_device_not_found(self, service):
        """Test device resolution when device is not registered."""
        with pytest.raises(ValueError) as exc_info:
            service._resolve_device("unknown-device")
        
        assert "not found in registry" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_execute_command_success(self, service):
        """Test successful command execution."""
        # Register device
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient.send_command
        service.tcp_client.send_command = AsyncMock(
            return_value='{"temperature": 25.5, "humidity": 60.2}'
        )
        
        # Execute command
        result = await service.execute_command(
            "device-001", 
            "READ_SENSOR", 
            ["temperature", "humidity"]
        )
        
        # Verify result
        assert result["temperature"] == 25.5
        assert result["humidity"] == 60.2
        
        # Verify TCPClient was called correctly
        service.tcp_client.send_command.assert_called_once_with(
            "192.168.1.100",
            23,
            "READ_SENSOR",
            "temperature",
            "humidity"
        )
    
    @pytest.mark.asyncio
    async def test_execute_command_device_not_registered(self, service):
        """Test command execution when device is not registered."""
        service.tcp_client.send_command = AsyncMock()
        
        with pytest.raises(ValueError) as exc_info:
            await service.execute_command(
                "unknown-device",
                "READ_SENSOR",
                ["temperature"]
            )
        
        assert "not found in registry" in str(exc_info.value)
        service.tcp_client.send_command.assert_not_called()
    
    @pytest.mark.asyncio
    async def test_execute_command_with_host_port_fallback(self, service):
        """Test command execution with host/port fallback when device not registered."""
        # Don't register device - use fallback host/port
        
        # Mock TCPClient.send_command
        service.tcp_client.send_command = AsyncMock(
            return_value='{"temperature": 25.5}'
        )
        
        # Execute command with explicit host/port
        result = await service.execute_command(
            "unregistered-device",
            "READ_SENSOR",
            ["temperature"],
            host="192.168.1.200",
            port=8080
        )
        
        # Verify result
        assert result["temperature"] == 25.5
        
        # Verify TCPClient was called with provided host/port
        service.tcp_client.send_command.assert_called_once_with(
            "192.168.1.200",
            8080,
            "READ_SENSOR",
            "temperature"
        )
    
    @pytest.mark.asyncio
    async def test_execute_command_host_port_overrides_registry(self, service):
        """Test that explicit host/port overrides registry."""
        # Register device with one host/port
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient.send_command
        service.tcp_client.send_command = AsyncMock(
            return_value='{"status": "ok"}'
        )
        
        # Execute command with different host/port
        result = await service.execute_command(
            "device-001",
            "GET_STATUS",
            [],
            host="192.168.1.200",
            port=8080
        )
        
        # Verify TCPClient was called with provided host/port, not registry
        service.tcp_client.send_command.assert_called_once_with(
            "192.168.1.200",
            8080,
            "GET_STATUS"
        )
    
    @pytest.mark.asyncio
    async def test_execute_command_connection_error(self, service):
        """Test command execution when TCP connection fails."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient to raise ConnectionError
        service.tcp_client.send_command = AsyncMock(
            side_effect=ConnectionError("Connection refused")
        )
        
        with pytest.raises(ConnectionError) as exc_info:
            await service.execute_command(
                "device-001",
                "READ_SENSOR",
                ["temperature"]
            )
        
        assert "Connection refused" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_execute_command_timeout(self, service):
        """Test command execution when TCP times out."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient to raise TimeoutError
        service.tcp_client.send_command = AsyncMock(
            side_effect=asyncio.TimeoutError("Device did not respond")
        )
        
        with pytest.raises(asyncio.TimeoutError):
            await service.execute_command(
                "device-001",
                "READ_SENSOR",
                ["temperature"]
            )
    
    @pytest.mark.asyncio
    async def test_validate_connection_success(self, service):
        """Test successful connection validation."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient.test_connection
        service.tcp_client.test_connection = AsyncMock(return_value=True)
        
        result = await service.validate_connection(
            "device-001",
            "192.168.1.100",
            23
        )
        
        assert result is True
        service.tcp_client.test_connection.assert_called_once_with(
            "192.168.1.100",
            23
        )
    
    @pytest.mark.asyncio
    async def test_validate_connection_failure(self, service):
        """Test connection validation when device is unreachable."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient.test_connection
        service.tcp_client.test_connection = AsyncMock(return_value=False)
        
        result = await service.validate_connection(
            "device-001",
            "192.168.1.100",
            23
        )
        
        assert result is False
    
    @pytest.mark.asyncio
    async def test_validate_connection_resolve_from_registry(self, service):
        """Test connection validation resolving host/port from registry."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient.test_connection
        service.tcp_client.test_connection = AsyncMock(return_value=True)
        
        # Call without host/port - should resolve from registry
        result = await service.validate_connection("device-001", None, None)
        
        assert result is True
        service.tcp_client.test_connection.assert_called_once_with(
            "192.168.1.100",
            23
        )
    
    @pytest.mark.asyncio
    async def test_validate_connection_device_not_registered(self, service):
        """Test connection validation when device not registered and no host/port."""
        service.tcp_client.test_connection = AsyncMock()
        
        result = await service.validate_connection(
            "unknown-device",
            None,
            None
        )
        
        assert result is False
        service.tcp_client.test_connection.assert_not_called()
    
    @pytest.mark.asyncio
    async def test_validate_connection_exception_handling(self, service):
        """Test connection validation handles exceptions gracefully."""
        service.register_device("device-001", "192.168.1.100", 23)
        
        # Mock TCPClient to raise exception
        service.tcp_client.test_connection = AsyncMock(
            side_effect=Exception("Unexpected error")
        )
        
        result = await service.validate_connection(
            "device-001",
            "192.168.1.100",
            23
        )
        
        assert result is False
    
    def test_parse_response_json(self, service):
        """Test parsing JSON response."""
        response_str = '{"temperature": 25.5, "humidity": 60.2}'
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["temperature"] == 25.5
        assert result["humidity"] == 60.2
    
    def test_parse_response_key_value_pairs(self, service):
        """Test parsing key=value response format."""
        response_str = "temperature=25.5 humidity=60.2 status=ok"
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["temperature"] == 25.5
        assert result["humidity"] == 60.2
        assert result["status"] == "ok"
    
    def test_parse_response_numeric_value(self, service):
        """Test parsing single numeric value."""
        response_str = "25.5"
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["value"] == 25.5
    
    def test_parse_response_integer_value(self, service):
        """Test parsing single integer value."""
        response_str = "42"
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["value"] == 42
        assert isinstance(result["value"], int)
    
    def test_parse_response_string_value(self, service):
        """Test parsing single string value."""
        response_str = "OK"
        
        result = service._parse_response(response_str, "RESET")
        
        assert result["value"] == "OK"
        assert result["raw_response"] == "OK"
    
    def test_parse_response_space_separated_values(self, service):
        """Test parsing space-separated values."""
        response_str = "25.5 60.2 1013.2"
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["values"] == ["25.5", "60.2", "1013.2"]
        assert result["raw_response"] == "25.5 60.2 1013.2"
    
    def test_parse_response_empty(self, service):
        """Test parsing empty response."""
        response_str = ""
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["status"] == "no_response"
        assert result["raw_response"] == ""
    
    def test_parse_response_whitespace_only(self, service):
        """Test parsing whitespace-only response."""
        response_str = "   \n\t  "
        
        result = service._parse_response(response_str, "READ_SENSOR")
        
        assert result["status"] == "no_response"
