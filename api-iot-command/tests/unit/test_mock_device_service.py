"""
Unit tests for MockDeviceService.

This module tests the mock device service implementation, verifying that
it correctly simulates device behavior including response times, mock data
generation, and failure simulation.
"""

import pytest
import asyncio
import time
from app.services.device_service import MockDeviceService


class TestMockDeviceService:
    """Test suite for MockDeviceService class."""
    
    @pytest.fixture
    def mock_service(self):
        """Provides a MockDeviceService instance for testing with no random failures."""
        return MockDeviceService(failure_rate=0.0)
    
    @pytest.fixture
    def mock_service_with_failures(self):
        """Provides a MockDeviceService instance with 5% failure rate."""
        return MockDeviceService(failure_rate=0.05)
    
    # Test basic command execution
    
    @pytest.mark.asyncio
    async def test_execute_command_returns_dict(self, mock_service):
        """Test that execute_command returns a dictionary."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["temperature"]
        )
        assert isinstance(result, dict)
    
    @pytest.mark.asyncio
    async def test_execute_command_response_time_bounds(self, mock_service):
        """
        Test that mock responses take between 100-500ms.
        Validates: Requirements 3.4
        """
        start_time = time.time()
        await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["temperature"]
        )
        elapsed_ms = (time.time() - start_time) * 1000
        
        # Allow small margin for test execution overhead
        assert 95 <= elapsed_ms <= 550, f"Response time {elapsed_ms}ms outside 100-500ms range"
    
    @pytest.mark.asyncio
    async def test_execute_command_multiple_calls_vary_timing(self, mock_service):
        """Test that response times vary across multiple calls."""
        times = []
        for _ in range(5):
            start_time = time.time()
            await mock_service.execute_command(
                device_id="device-001",
                command="GET_STATUS",
                parameters=[]
            )
            elapsed_ms = (time.time() - start_time) * 1000
            times.append(elapsed_ms)
        
        # Times should not all be identical (randomness check)
        assert len(set(times)) > 1, "Response times should vary"
    
    # Test READ_SENSOR command responses
    
    @pytest.mark.asyncio
    async def test_read_sensor_temperature(self, mock_service):
        """Test READ_SENSOR command with temperature parameter."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["temperature"]
        )
        
        assert "temperature" in result
        assert isinstance(result["temperature"], (int, float))
        assert 15.0 <= result["temperature"] <= 35.0
        assert "timestamp" in result
    
    @pytest.mark.asyncio
    async def test_read_sensor_humidity(self, mock_service):
        """Test READ_SENSOR command with humidity parameter."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["humidity"]
        )
        
        assert "humidity" in result
        assert isinstance(result["humidity"], (int, float))
        assert 30.0 <= result["humidity"] <= 90.0
        assert "timestamp" in result
    
    @pytest.mark.asyncio
    async def test_read_sensor_multiple_parameters(self, mock_service):
        """Test READ_SENSOR command with multiple sensor types."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["temperature", "humidity", "pressure"]
        )
        
        assert "temperature" in result
        assert "humidity" in result
        assert "pressure" in result
        assert "timestamp" in result
        
        # Verify value ranges
        assert 15.0 <= result["temperature"] <= 35.0
        assert 30.0 <= result["humidity"] <= 90.0
        assert 980.0 <= result["pressure"] <= 1040.0
    
    @pytest.mark.asyncio
    async def test_read_sensor_soil_moisture(self, mock_service):
        """Test READ_SENSOR command with soil_moisture parameter."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["soil_moisture"]
        )
        
        assert "soil_moisture" in result
        assert 0.0 <= result["soil_moisture"] <= 100.0
    
    @pytest.mark.asyncio
    async def test_read_sensor_light(self, mock_service):
        """Test READ_SENSOR command with light parameter."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["light"]
        )
        
        assert "light" in result
        assert 0.0 <= result["light"] <= 100000.0
    
    @pytest.mark.asyncio
    async def test_read_sensor_unknown_parameter(self, mock_service):
        """Test READ_SENSOR command with unknown sensor type."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["unknown_sensor"]
        )
        
        assert "unknown_sensor" in result
        assert isinstance(result["unknown_sensor"], (int, float))
    
    # Test SET_VALVE command responses
    
    @pytest.mark.asyncio
    async def test_set_valve_open(self, mock_service):
        """Test SET_VALVE command with open action."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_VALVE",
            parameters=["open"]
        )
        
        assert result["status"] == "open"
        assert result["position"] == 100
        assert "valve_id" in result
        assert "timestamp" in result
    
    @pytest.mark.asyncio
    async def test_set_valve_close(self, mock_service):
        """Test SET_VALVE command with close action."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_VALVE",
            parameters=["close"]
        )
        
        assert result["status"] == "close"
        assert result["position"] == 0
        assert "valve_id" in result
        assert "timestamp" in result
    
    @pytest.mark.asyncio
    async def test_set_valve_with_valve_id(self, mock_service):
        """Test SET_VALVE command with specific valve ID."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_VALVE",
            parameters=["open", "valve-123"]
        )
        
        assert result["valve_id"] == "valve-123"
        assert result["status"] == "open"
    
    # Test GET_STATUS command responses
    
    @pytest.mark.asyncio
    async def test_get_status(self, mock_service):
        """Test GET_STATUS command returns device status."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="GET_STATUS",
            parameters=[]
        )
        
        assert result["device_id"] == "device-001"
        assert result["status"] == "online"
        assert "uptime_seconds" in result
        assert isinstance(result["uptime_seconds"], int)
        assert 0 <= result["uptime_seconds"] <= 86400
        assert "firmware_version" in result
        assert "last_communication" in result
    
    # Test SET_CONFIG command responses
    
    @pytest.mark.asyncio
    async def test_set_config(self, mock_service):
        """Test SET_CONFIG command with configuration parameters."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_CONFIG",
            parameters=["interval", "60", "threshold", "25"]
        )
        
        assert result["status"] == "configured"
        assert "updated_parameters" in result
        assert result["updated_parameters"]["interval"] == "60"
        assert result["updated_parameters"]["threshold"] == "25"
        assert "timestamp" in result
    
    @pytest.mark.asyncio
    async def test_set_config_empty_parameters(self, mock_service):
        """Test SET_CONFIG command with no parameters."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_CONFIG",
            parameters=[]
        )
        
        assert result["status"] == "configured"
        assert result["updated_parameters"] == {}
    
    # Test RESET command responses
    
    @pytest.mark.asyncio
    async def test_reset_command(self, mock_service):
        """Test RESET command returns reset confirmation."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="RESET",
            parameters=[]
        )
        
        assert result["device_id"] == "device-001"
        assert result["status"] == "reset_complete"
        assert "timestamp" in result
    
    # Test unknown command handling
    
    @pytest.mark.asyncio
    async def test_unknown_command(self, mock_service):
        """Test that unknown commands return generic response."""
        result = await mock_service.execute_command(
            device_id="device-001",
            command="UNKNOWN_COMMAND",
            parameters=["param1", "param2"]
        )
        
        assert result["command"] == "UNKNOWN_COMMAND"
        assert result["status"] == "executed"
        assert result["parameters"] == ["param1", "param2"]
        assert "timestamp" in result
    
    # Test failure simulation
    
    @pytest.mark.asyncio
    async def test_random_failure_simulation(self, mock_service_with_failures, monkeypatch):
        """
        Test that 5% random failures occur.
        Validates: Requirements 3.1, 3.2
        """
        from random import Random
        from unittest.mock import AsyncMock
        monkeypatch.setattr("app.services.device_service.random.random", Random(42).random)
        monkeypatch.setattr("app.services.device_service.asyncio.sleep", AsyncMock())
        # Run many iterations to test failure rate
        failures = 0
        successes = 0
        iterations = 200
        
        for i in range(iterations):
            try:
                await mock_service_with_failures.execute_command(
                    device_id=f"device-{i:03d}",
                    command="GET_STATUS",
                    parameters=[]
                )
                successes += 1
            except ConnectionError as e:
                failures += 1
                # Verify error message format
                assert "Simulated connection failure" in str(e)
                assert "device-" in str(e)
        
        # With 200 iterations and 5% failure rate, expect ~10 failures
        # Allow range of 2-18 failures (roughly 1-9% to account for randomness)
        assert 2 <= failures <= 18, f"Expected ~10 failures, got {failures}"
        assert successes + failures == iterations
    
    # Test validate_connection method
    
    @pytest.mark.asyncio
    async def test_validate_connection_returns_true(self, mock_service):
        """
        Test that validate_connection always returns True in mock mode.
        Validates: Requirements 3.2
        """
        result = await mock_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        assert result is True
    
    @pytest.mark.asyncio
    async def test_validate_connection_has_delay(self, mock_service):
        """Test that validate_connection has realistic delay."""
        start_time = time.time()
        await mock_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        elapsed_ms = (time.time() - start_time) * 1000
        
        # Should have small delay (50-150ms)
        assert 45 <= elapsed_ms <= 200
    
    @pytest.mark.asyncio
    async def test_validate_connection_ignores_host_port(self, mock_service):
        """Test that validate_connection ignores host/port in mock mode."""
        # Should work with any host/port values
        result1 = await mock_service.validate_connection(
            device_id="device-001",
            host="invalid-host",
            port=99999
        )
        result2 = await mock_service.validate_connection(
            device_id="device-002",
            host="",
            port=0
        )
        
        assert result1 is True
        assert result2 is True
    
    # Test response format consistency
    
    @pytest.mark.asyncio
    async def test_all_responses_include_timestamp(self, mock_service):
        """
        Test that all command responses include timestamp.
        Validates: Requirements 3.5
        """
        commands = [
            ("READ_SENSOR", ["temperature"]),
            ("SET_VALVE", ["open"]),
            ("GET_STATUS", []),
            ("SET_CONFIG", ["key", "value"]),
            ("RESET", []),
            ("UNKNOWN", [])
        ]
        
        for command, params in commands:
            result = await mock_service.execute_command(
                device_id="device-001",
                command=command,
                parameters=params
            )
            assert "timestamp" in result, f"Command {command} missing timestamp"
    
    @pytest.mark.asyncio
    async def test_response_format_matches_real_devices(self, mock_service):
        """
        Test that mock responses match real device format.
        Validates: Requirements 3.5
        """
        # Test sensor response format
        sensor_result = await mock_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters=["temperature", "humidity"]
        )
        
        # Should have numeric values and timestamp
        assert isinstance(sensor_result["temperature"], (int, float))
        assert isinstance(sensor_result["humidity"], (int, float))
        assert isinstance(sensor_result["timestamp"], str)
        
        # Test valve response format
        valve_result = await mock_service.execute_command(
            device_id="device-001",
            command="SET_VALVE",
            parameters=["open"]
        )
        
        # Should have status, position, valve_id, timestamp
        assert "status" in valve_result
        assert "position" in valve_result
        assert "valve_id" in valve_result
        assert "timestamp" in valve_result
        assert isinstance(valve_result["position"], int)
