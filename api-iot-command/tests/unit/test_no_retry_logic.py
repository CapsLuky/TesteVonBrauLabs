"""
Tests to verify that Python Agent does NOT implement retry logic.

The retry responsibility belongs to the Backend C# (using Polly).
The Python Agent should fail fast and let the Backend handle retries.

Validates: Requirement 10.5
"""

import pytest
import asyncio
from unittest.mock import AsyncMock, patch, MagicMock
from app.services.device_service import DeviceService, RealDeviceService


class TestNoRetryLogic:
    """
    Verify that Python Agent does NOT retry on failures.
    
    Validates: Requirement 10.5 - Python Agent should NOT do automatic retry
    """
    
    @pytest.mark.asyncio
    async def test_real_device_service_does_not_retry_on_connection_error(self):
        """
        Verify that RealDeviceService fails immediately on connection error
        without retrying.
        
        Validates: Requirement 10.5
        """
        # Arrange
        service = RealDeviceService(tcp_timeout=5)
        
        # Mock TCPClient to always fail
        call_count = 0
        
        async def mock_send_command(*args, **kwargs):
            nonlocal call_count
            call_count += 1
            raise ConnectionError("Connection refused")
        
        service.tcp_client.send_command = mock_send_command
        
        # Register a test device
        service.register_device("test-device", "192.168.1.100", 9999)
        
        # Act & Assert
        with pytest.raises(ConnectionError, match="Connection refused"):
            await service.execute_command(
                device_id="test-device",
                command="READ_TEMP",
                parameters=["celsius"]
            )
        
        # Verify: Should have been called exactly ONCE (no retry)
        assert call_count == 1, f"Expected 1 call, but got {call_count} calls"
    
    @pytest.mark.asyncio
    async def test_real_device_service_does_not_retry_on_timeout(self):
        """
        Verify that RealDeviceService fails immediately on timeout
        without retrying.
        
        Validates: Requirement 10.5
        """
        # Arrange
        service = RealDeviceService(tcp_timeout=5)
        
        # Mock TCPClient to always timeout
        call_count = 0
        
        async def mock_send_command(*args, **kwargs):
            nonlocal call_count
            call_count += 1
            raise asyncio.TimeoutError("Command timeout")
        
        service.tcp_client.send_command = mock_send_command
        
        # Register a test device
        service.register_device("test-device", "192.168.1.100", 9999)
        
        # Act & Assert
        with pytest.raises(asyncio.TimeoutError):
            await service.execute_command(
                device_id="test-device",
                command="READ_TEMP",
                parameters=["celsius"]
            )
        
        # Verify: Should have been called exactly ONCE (no retry)
        assert call_count == 1, f"Expected 1 call, but got {call_count} calls"
    
    @pytest.mark.asyncio
    async def test_device_service_orchestrator_does_not_retry(self):
        """
        Verify that DeviceService orchestrator does not add retry logic.
        
        Validates: Requirement 10.5
        """
        # Arrange
        service = DeviceService(use_mock=False, tcp_timeout=5)
        
        # Mock the real implementation to track calls
        call_count = 0
        
        async def mock_execute(*args, **kwargs):
            nonlocal call_count
            call_count += 1
            raise ConnectionError("Connection failed")
        
        service.implementation.execute_command = mock_execute
        
        # Act & Assert
        with pytest.raises(ConnectionError):
            await service.execute_command(
                device_id="test-device",
                command="READ_TEMP",
                parameters={"unit":"celsius"},
                host="192.168.1.100",
                port=9999
            )
        
        # Verify: Should have been called exactly ONCE (no retry)
        assert call_count == 1, f"Expected 1 call, but got {call_count} calls"
    
    @pytest.mark.asyncio
    async def test_validate_connection_does_not_retry(self):
        """
        Verify that connection validation does not retry on failure.
        
        Validates: Requirement 10.5
        """
        # Arrange
        service = RealDeviceService(tcp_timeout=5)
        
        # Mock TCPClient.test_connection to track calls
        call_count = 0
        
        async def mock_test_connection(*args, **kwargs):
            nonlocal call_count
            call_count += 1
            raise ConnectionError("Connection failed")
        
        service.register_device("test-device", "192.0.2.1", 9999)
        service.tcp_client.test_connection = mock_test_connection
        
        # Act
        result = await service.validate_connection(
            device_id="test-device",
            host="192.168.1.100",
            port=9999
        )
        
        # Assert
        # validate_connection catches exceptions and returns False
        assert result is False
        
        # Verify: Should have been called exactly ONCE (no retry)
        assert call_count == 1, f"Expected 1 call, but got {call_count} calls"
    
    def test_no_retry_configuration_in_device_service(self):
        """
        Verify that DeviceService has no retry-related configuration.
        
        This is a structural test to ensure no retry logic is accidentally added.
        
        Validates: Requirement 10.5
        """
        # Arrange & Act
        service = DeviceService(use_mock=False, tcp_timeout=30)
        
        # Assert: Check that service has no retry-related attributes
        assert not hasattr(service, 'retry_count'), "DeviceService should not have retry_count"
        assert not hasattr(service, 'retry_delay'), "DeviceService should not have retry_delay"
        assert not hasattr(service, 'max_retries'), "DeviceService should not have max_retries"
        assert not hasattr(service, 'backoff'), "DeviceService should not have backoff"
        
        # Check RealDeviceService as well
        real_service = RealDeviceService(tcp_timeout=30)
        assert not hasattr(real_service, 'retry_count'), "RealDeviceService should not have retry_count"
        assert not hasattr(real_service, 'retry_delay'), "RealDeviceService should not have retry_delay"
        assert not hasattr(real_service, 'max_retries'), "RealDeviceService should not have max_retries"
        assert not hasattr(real_service, 'backoff'), "RealDeviceService should not have backoff"
    
    @pytest.mark.asyncio
    async def test_multiple_failures_are_not_retried(self):
        """
        Verify that even with multiple potential failure points,
        no retry logic is triggered.
        
        Validates: Requirement 10.5
        """
        # Arrange
        service = RealDeviceService(tcp_timeout=5)
        
        # Track all calls
        calls = []
        
        async def mock_send_command(*args, **kwargs):
            calls.append(("send_command", args, kwargs))
            raise ConnectionError("Connection failed")
        
        service.tcp_client.send_command = mock_send_command
        service.register_device("test-device", "192.168.1.100", 9999)
        
        # Act & Assert - Try multiple times manually
        for i in range(3):
            with pytest.raises(ConnectionError):
                await service.execute_command(
                    device_id="test-device",
                    command="READ_TEMP",
                    parameters=["celsius"]
                )
        
        # Verify: Should have exactly 3 calls (one per manual attempt)
        # If there was internal retry, we'd see more calls
        assert len(calls) == 3, f"Expected 3 calls (one per manual attempt), but got {len(calls)}"
    
    @pytest.mark.asyncio
    async def test_error_propagation_is_immediate(self):
        """
        Verify that errors are propagated immediately without delay
        (which would indicate retry with backoff).
        
        Validates: Requirement 10.5
        """
        import time
        
        # Arrange
        service = RealDeviceService(tcp_timeout=5)
        
        async def mock_send_command(*args, **kwargs):
            raise ConnectionError("Connection failed")
        
        service.tcp_client.send_command = mock_send_command
        service.register_device("test-device", "192.168.1.100", 9999)
        
        # Act
        start_time = time.time()
        
        with pytest.raises(ConnectionError):
            await service.execute_command(
                device_id="test-device",
                command="READ_TEMP",
                parameters=["celsius"]
            )
        
        elapsed_time = time.time() - start_time
        
        # Assert: Should fail immediately (< 100ms)
        # If there was retry with backoff, it would take much longer
        assert elapsed_time < 0.1, f"Error should propagate immediately, but took {elapsed_time:.3f}s"


class TestRetryIsBackendResponsibility:
    """
    Document that retry is the Backend C#'s responsibility, not Python Agent's.
    
    Validates: Requirement 10.5
    """
    
    def test_retry_responsibility_documentation(self):
        """
        This test documents the architectural decision that retry logic
        belongs to the Backend C# (using Polly), not the Python Agent.
        
        Rationale:
        - Backend C# has better visibility into the overall system state
        - Backend C# can implement sophisticated retry policies (exponential backoff, circuit breaker)
        - Python Agent should be simple and fast-failing
        - Retry at the HTTP layer (Backend → Python Agent) is more appropriate than at TCP layer
        
        Validates: Requirement 10.5
        """
        # This is a documentation test - it always passes
        # Its purpose is to document the architectural decision
        assert True, (
            "Retry logic is implemented in Backend C# using Polly. "
            "Python Agent should fail fast and let Backend handle retries."
        )
