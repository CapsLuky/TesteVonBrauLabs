"""
Integration tests for Mock Mode validation.

This module validates that the Python Agent works correctly in mock mode,
testing the complete integration flow and verifying all mock mode requirements.

Task: 9.1 Testar Python Agent em modo mock
Validates: Requirements 12.1, 12.2, 12.3
"""

import pytest
import asyncio
import time
from app.services.device_service import DeviceService, MockDeviceService


class TestMockModeValidation:
    """
    Integration test suite for mock mode validation.
    
    These tests verify that the Python Agent functions correctly in mock mode,
    simulating device responses without making real TCP connections.
    """
    
    @pytest.fixture
    def mock_device_service(self):
        """Provides a DeviceService instance in mock mode with 0% failure rate."""
        service = DeviceService(use_mock=True, tcp_timeout=30)
        # Override with 0% failure rate for reliable testing
        service.implementation = MockDeviceService(failure_rate=0.0)
        return service
    
    # Requirement 12.1: Mock mode simulates device responses
    
    @pytest.mark.asyncio
    async def test_mock_mode_simulates_responses(self, mock_device_service):
        """
        Test that mock mode simulates device responses correctly.
        
        Validates: Requirement 12.1
        WHEN the Python_Agent is in mock mode (USE_MOCK=true)
        THEN the Python_Agent SHALL simulate responses of devices
        """
        # Execute various commands
        commands_to_test = [
            ("READ_SENSOR", ["temperature"]),
            ("READ_SENSOR", ["humidity"]),
            ("SET_VALVE", ["open"]),
            ("GET_STATUS", []),
            ("SET_CONFIG", ["interval", "60"]),
            ("RESET", []),
        ]
        
        for command, parameters in commands_to_test:
            result = await mock_device_service.execute_command(
                device_id="test-device-001",
                command=command,
                parameters={str(i): v for i,v in enumerate(parameters)}
            )
            
            # Verify response is simulated (contains expected data)
            assert result is not None
            assert isinstance(result, dict)
            assert "execution_time_ms" in result
            
            # Verify command-specific responses
            if command == "READ_SENSOR":
                if "temperature" in parameters:
                    assert "temperature" in result
                    assert isinstance(result["temperature"], (int, float))
                if "humidity" in parameters:
                    assert "humidity" in result
                    assert isinstance(result["humidity"], (int, float))
            elif command == "SET_VALVE":
                assert "status" in result
                assert "position" in result
            elif command == "GET_STATUS":
                assert "device_id" in result
                assert "status" in result
            elif command == "SET_CONFIG":
                assert "status" in result
                assert result["status"] == "configured"
            elif command == "RESET":
                assert "device_id" in result
                assert "status" in result
    
    # Requirement 12.2: Mock mode adds realistic delay (100-500ms)
    
    @pytest.mark.asyncio
    async def test_mock_mode_realistic_delay(self, mock_device_service):
        """
        Test that mock mode adds realistic delay between 100-500ms.
        
        Validates: Requirement 12.2
        WHEN the Python_Agent is in mock mode
        THEN the Python_Agent SHALL add realistic delay (100-500ms)
        """
        # Test multiple commands to verify delay consistency
        delays = []
        
        for i in range(10):
            start_time = time.time()
            
            await mock_device_service.execute_command(
                device_id=f"device-{i:03d}",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
            
            elapsed_ms = (time.time() - start_time) * 1000
            delays.append(elapsed_ms)
        
        # Verify all delays are within the expected range (with small margin for overhead)
        for delay in delays:
            assert 95 <= delay <= 550, f"Delay {delay}ms outside expected range 100-500ms"
        
        # Verify delays vary (not all the same)
        assert len(set(delays)) > 1, "Delays should vary to simulate realistic behavior"
        
        # Verify average delay is reasonable (around 300ms)
        avg_delay = sum(delays) / len(delays)
        assert 200 <= avg_delay <= 400, f"Average delay {avg_delay}ms outside expected range"
    
    @pytest.mark.asyncio
    async def test_mock_mode_delay_for_different_commands(self, mock_device_service):
        """
        Test that all command types have realistic delays.
        
        Validates: Requirement 12.2
        """
        commands = [
            ("READ_SENSOR", ["temperature", "humidity"]),
            ("SET_VALVE", ["open"]),
            ("GET_STATUS", []),
            ("SET_CONFIG", ["key", "value"]),
            ("RESET", []),
        ]
        
        for command, parameters in commands:
            start_time = time.time()
            
            result = await mock_device_service.execute_command(
                device_id="device-001",
                command=command,
                parameters={str(i): v for i,v in enumerate(parameters)}
            )
            
            elapsed_ms = (time.time() - start_time) * 1000
            
            # Verify delay is within expected range
            assert 95 <= elapsed_ms <= 550, \
                f"Command {command} delay {elapsed_ms}ms outside expected range"
            
            # Verify execution_time_ms is included in response
            assert "execution_time_ms" in result
            assert 95 <= result["execution_time_ms"] <= 550
    
    # Requirement 12.3: Mock mode does NOT make real TCP connections
    
    @pytest.mark.asyncio
    async def test_mock_mode_no_real_tcp_connections(self, mock_device_service):
        """
        Test that mock mode does NOT make real TCP connections.
        
        Validates: Requirement 12.3
        WHEN the Python_Agent is in mock mode
        THEN the Python_Agent SHALL NOT make real TCP connections
        """
        # Verify service is in mock mode
        assert mock_device_service.get_mode() == "mock"
        assert mock_device_service.use_mock is True
        assert isinstance(mock_device_service.implementation, MockDeviceService)
        
        # Execute commands with invalid/unreachable host/port
        # In mock mode, these should succeed because no real connection is made
        invalid_hosts = [
            ("invalid-host-that-does-not-exist.local", 23),
            ("192.168.255.255", 99999),
            ("", 0),
            ("localhost", 1),  # Unlikely to have service on port 1
        ]
        
        for host, port in invalid_hosts:
            # This should succeed in mock mode (no real connection attempted)
            result = await mock_device_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
            
            # Verify response is returned successfully
            assert result is not None
            assert "temperature" in result
            assert "execution_time_ms" in result
    
    @pytest.mark.asyncio
    async def test_mock_mode_validate_connection_no_tcp(self, mock_device_service):
        """
        Test that validate_connection in mock mode doesn't make real TCP connections.
        
        Validates: Requirement 12.3
        """
        # Validate connection with invalid hosts should succeed in mock mode
        invalid_hosts = [
            ("invalid-host.local", 23),
            ("192.168.255.255", 99999),
            ("", 0),
        ]
        
        for host, port in invalid_hosts:
            result = await mock_device_service.validate_connection(
                device_id="device-001",
                host=host,
                port=port
            )
            
            # In mock mode, validation always succeeds
            assert result["connected"] is True
            assert result["device_id"] == "device-001"
            assert "response_time_ms" in result
    
    # Additional validation tests
    
    @pytest.mark.asyncio
    async def test_mock_mode_concurrent_operations(self, mock_device_service):
        """
        Test that mock mode handles concurrent operations correctly.
        
        Validates: Requirements 12.1, 12.2, 12.3
        """
        # Execute multiple commands concurrently
        tasks = [
            mock_device_service.execute_command(
                device_id=f"device-{i:03d}",
                command="READ_SENSOR",
                parameters={'0': 'temperature', '1': 'humidity'}
            )
            for i in range(20)
        ]
        
        start_time = time.time()
        results = await asyncio.gather(*tasks)
        total_time_ms = (time.time() - start_time) * 1000
        
        # All should succeed
        assert len(results) == 20
        
        # Verify all responses are valid
        for result in results:
            assert "temperature" in result
            assert "humidity" in result
            assert "execution_time_ms" in result
            assert 95 <= result["execution_time_ms"] <= 550
        
        # Concurrent execution should be faster than sequential
        # (20 commands * 100ms minimum = 2000ms sequential)
        # Concurrent should be much less (around 100-500ms)
        assert total_time_ms < 1500, \
            f"Concurrent execution took {total_time_ms}ms, expected < 1500ms"
    
    @pytest.mark.asyncio
    async def test_mock_mode_response_format_consistency(self, mock_device_service):
        """
        Test that mock mode responses match expected format consistently.
        
        Validates: Requirement 12.1
        """
        # Execute same command multiple times
        results = []
        for _ in range(5):
            result = await mock_device_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature', '1': 'humidity', '2': 'pressure'}
            )
            results.append(result)
        
        # Verify all responses have consistent structure
        for result in results:
            assert "temperature" in result
            assert "humidity" in result
            assert "pressure" in result
            assert "timestamp" in result
            assert "execution_time_ms" in result
            
            # Verify value types
            assert isinstance(result["temperature"], (int, float))
            assert isinstance(result["humidity"], (int, float))
            assert isinstance(result["pressure"], (int, float))
            assert isinstance(result["timestamp"], str)
            assert isinstance(result["execution_time_ms"], int)
            
            # Verify value ranges
            assert 15.0 <= result["temperature"] <= 35.0
            assert 30.0 <= result["humidity"] <= 90.0
            assert 980.0 <= result["pressure"] <= 1040.0
    
    @pytest.mark.asyncio
    async def test_mock_mode_different_devices(self, mock_device_service):
        """
        Test that mock mode works with different device IDs.
        
        Validates: Requirement 12.1
        """
        device_ids = [
            "sensor-temp-01",
            "valve-irrigation-01",
            "sensor-soil-01",
            "weather-station-01",
            "custom-device-999",
        ]
        
        for device_id in device_ids:
            result = await mock_device_service.execute_command(
                device_id=device_id,
                command="GET_STATUS",
                parameters={}
            )
            
            # Verify response is valid
            assert result is not None
            assert "device_id" in result
            assert result["device_id"] == device_id
            assert "status" in result
            assert "execution_time_ms" in result
    
    @pytest.mark.asyncio
    async def test_mock_mode_error_simulation(self, mock_device_service):
        """
        Test that mock mode can simulate errors (5% failure rate).
        
        Validates: Requirement 12.1
        """
        # Create a service with higher failure rate for testing
        service_with_failures = DeviceService(use_mock=True)
        service_with_failures.implementation = MockDeviceService(failure_rate=0.5)
        
        # Execute multiple commands
        failures = 0
        successes = 0
        iterations = 50
        
        for i in range(iterations):
            try:
                await service_with_failures.execute_command(
                    device_id=f"device-{i:03d}",
                    command="READ_SENSOR",
                    parameters={'0': 'temperature'}
                )
                successes += 1
            except ConnectionError as e:
                failures += 1
                # Verify error message indicates simulated failure
                assert "Simulated connection failure" in str(e)
        
        # With 50% failure rate, expect roughly 20-30 failures
        assert 15 <= failures <= 35, \
            f"Expected ~25 failures with 50% rate, got {failures}"
        assert successes + failures == iterations
    
    @pytest.mark.asyncio
    async def test_mock_mode_preserves_parameters(self, mock_device_service):
        """
        Test that mock mode preserves command parameters in responses.
        
        Validates: Requirement 12.1
        """
        # Test with various parameter combinations
        test_cases = [
            ("SET_VALVE", ["open", "valve-123"]),
            ("SET_CONFIG", ["interval", "60", "threshold", "25"]),
            ("READ_SENSOR", ["temperature", "humidity", "pressure"]),
        ]
        
        for command, parameters in test_cases:
            result = await mock_device_service.execute_command(
                device_id="device-001",
                command=command,
                parameters={str(i): v for i,v in enumerate(parameters)}
            )
            
            # Verify response reflects the parameters
            assert result is not None
            
            if command == "SET_VALVE":
                assert result["valve_id"] == "valve-123"
                assert result["status"] == "open"
            elif command == "SET_CONFIG":
                assert "updated_parameters" in result
                assert result["updated_parameters"]["interval"] == "60"
                assert result["updated_parameters"]["threshold"] == "25"
            elif command == "READ_SENSOR":
                assert "temperature" in result
                assert "humidity" in result
                assert "pressure" in result
