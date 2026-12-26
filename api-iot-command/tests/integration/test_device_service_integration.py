"""
Integration tests for DeviceService orchestrator.

This module tests the complete flow through the DeviceService orchestrator,
verifying that it correctly integrates with mock implementations and provides
the expected behavior for end-to-end scenarios.
"""

import pytest
import asyncio
from app.services.device_service import DeviceService, MockDeviceService


class TestDeviceServiceIntegration:
    """Integration test suite for DeviceService orchestrator."""
    
    @pytest.fixture
    def device_service(self):
        """Provides a DeviceService instance in mock mode with 0% failure rate."""
        service = DeviceService(use_mock=True, tcp_timeout=30)
        # Override with 0% failure rate for reliable testing
        service.implementation = MockDeviceService(failure_rate=0.0)
        return service
    
    @pytest.mark.asyncio
    async def test_complete_command_execution_flow(self, device_service):
        """
        Test complete flow: request → orchestrator → mock → response.
        Validates: Requirements 3.1, 5.4
        """
        # Execute command
        result = await device_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters={'0': 'temperature', '1': 'humidity'}
        )
        
        # Verify complete response
        assert result["temperature"] is not None
        assert result["humidity"] is not None
        assert result["timestamp"] is not None
        assert result["execution_time_ms"] > 0
        
        # Verify execution time is reasonable (100-500ms + overhead)
        assert 95 <= result["execution_time_ms"] <= 600
    
    @pytest.mark.asyncio
    async def test_complete_validation_flow(self, device_service):
        """
        Test complete validation flow: request → orchestrator → mock → response.
        Validates: Requirements 3.1, 5.4
        """
        # Validate connection
        result = await device_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        # Verify complete response
        assert result["device_id"] == "device-001"
        assert result["connected"] is True
        assert result["response_time_ms"] > 0
        assert "error" not in result
    
    @pytest.mark.asyncio
    async def test_multiple_devices_sequential(self, device_service):
        """Test executing commands on multiple devices sequentially."""
        devices = ["device-001", "device-002", "device-003"]
        results = []
        
        for device_id in devices:
            result = await device_service.execute_command(
                device_id=device_id,
                command="GET_STATUS",
                parameters={}
            )
            results.append(result)
        
        # All should succeed
        assert len(results) == 3
        for i, result in enumerate(results):
            assert result["device_id"] == devices[i]
            assert result["status"] == "online"
            assert "execution_time_ms" in result
    
    @pytest.mark.asyncio
    async def test_multiple_devices_concurrent(self, device_service):
        """
        Test executing commands on multiple devices concurrently.
        Validates: Requirements 12.5
        """
        devices = ["device-001", "device-002", "device-003", "device-004", "device-005"]
        
        # Execute all commands concurrently
        tasks = [
            device_service.execute_command(
                device_id=device_id,
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
            for device_id in devices
        ]
        
        results = await asyncio.gather(*tasks)
        
        # All should succeed
        assert len(results) == 5
        for result in results:
            assert "temperature" in result
            assert "execution_time_ms" in result
            assert result["execution_time_ms"] >= 95
    
    @pytest.mark.asyncio
    async def test_mixed_operations_concurrent(self, device_service):
        """Test mixing execute and validate operations concurrently."""
        # Mix of execute and validate operations
        tasks = [
            device_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            ),
            device_service.validate_connection(
                device_id="device-002",
                host="192.168.1.100",
                port=23
            ),
            device_service.execute_command(
                device_id="device-003",
                command="GET_STATUS",
                parameters={}
            ),
            device_service.validate_connection(
                device_id="device-004",
                host="192.168.1.101",
                port=23
            ),
        ]
        
        results = await asyncio.gather(*tasks)
        
        # All should succeed
        assert len(results) == 4
        
        # First result is execute command
        assert "temperature" in results[0]
        assert "execution_time_ms" in results[0]
        
        # Second result is validation
        assert results[1]["device_id"] == "device-002"
        assert results[1]["connected"] is True
        
        # Third result is execute command
        assert results[2]["device_id"] == "device-003"
        assert results[2]["status"] == "online"
        
        # Fourth result is validation
        assert results[3]["device_id"] == "device-004"
        assert results[3]["connected"] is True
    
    @pytest.mark.asyncio
    async def test_error_handling_preserves_timing(self, device_service):
        """Test that errors still include timing information."""
        # Create service with 100% failure rate
        device_service.implementation.failure_rate = 1.0
        
        with pytest.raises(ConnectionError):
            await device_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
        
        # Error should have been logged with timing (verified in unit tests)
        # This test verifies the integration flow handles errors correctly
    
    @pytest.mark.asyncio
    async def test_mode_switching(self):
        """Test that mode can be switched between mock and production."""
        # Create mock mode service
        mock_service = DeviceService(use_mock=True)
        assert mock_service.get_mode() == "mock"
        
        # Create production mode service
        prod_service = DeviceService(use_mock=False)
        assert prod_service.get_mode() == "production"
        
        # Both should be independent
        assert mock_service.get_mode() == "mock"
        assert prod_service.get_mode() == "production"
    
    @pytest.mark.asyncio
    async def test_different_command_types(self, device_service):
        """Test orchestrator handles different command types correctly."""
        # Test various command types
        commands = [
            ("READ_SENSOR", ["temperature"]),
            ("SET_VALVE", ["open"]),
            ("GET_STATUS", []),
            ("SET_CONFIG", ["interval", "60"]),
            ("RESET", []),
        ]
        
        for command, params in commands:
            result = await device_service.execute_command(
                device_id="device-001",
                command=command,
                parameters={str(i): v for i,v in enumerate(params)}
            )
            
            # All should include execution time
            assert "execution_time_ms" in result
            assert result["execution_time_ms"] > 0
            
            # All should include timestamp
            assert "timestamp" in result
