"""
Unit tests for DeviceService orchestrator.

This module tests the DeviceService orchestrator class, verifying:
- Factory pattern implementation selection
- Execution time measurement
- Structured logging
- Error handling and routing
"""

import pytest
import asyncio
import time
import logging
from unittest.mock import Mock, AsyncMock, patch
from app.services.device_service import DeviceService, MockDeviceService, RealDeviceService


class TestDeviceServiceOrchestrator:
    """Test suite for DeviceService orchestrator class."""
    
    @pytest.fixture
    def mock_mode_service(self):
        """Provides a DeviceService in mock mode."""
        return DeviceService(use_mock=True, tcp_timeout=30)
    
    @pytest.fixture
    def production_mode_service(self):
        """Provides a DeviceService in production mode."""
        return DeviceService(use_mock=False, tcp_timeout=30)
    
    # Test factory pattern implementation selection
    
    def test_factory_selects_mock_implementation(self, mock_mode_service):
        """
        Test that factory pattern selects MockDeviceService when use_mock=True.
        Validates: Requirements 3.1
        """
        assert isinstance(mock_mode_service.implementation, MockDeviceService)
        assert mock_mode_service.use_mock is True
    
    def test_factory_selects_real_implementation(self, production_mode_service):
        """
        Test that factory pattern selects RealDeviceService when use_mock=False.
        Validates: Requirements 3.1
        """
        assert isinstance(production_mode_service.implementation, RealDeviceService)
        assert production_mode_service.use_mock is False
    
    def test_get_mode_returns_mock(self, mock_mode_service):
        """Test that get_mode returns 'mock' for mock mode."""
        assert mock_mode_service.get_mode() == "mock"
    
    def test_get_mode_returns_production(self, production_mode_service):
        """Test that get_mode returns 'production' for production mode."""
        assert production_mode_service.get_mode() == "production"
    
    # Test execution time measurement
    
    @pytest.mark.asyncio
    async def test_execute_command_measures_execution_time(self, mock_mode_service):
        """
        Test that execute_command measures and includes execution time.
        Validates: Requirements 5.4
        """
        result = await mock_mode_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters={'0': 'temperature'}
        )
        
        # Should include execution_time_ms in result
        assert "execution_time_ms" in result
        assert isinstance(result["execution_time_ms"], int)
        assert result["execution_time_ms"] > 0
        
        # Should be at least 100ms due to mock delay
        assert result["execution_time_ms"] >= 95
    
    @pytest.mark.asyncio
    async def test_execute_command_timing_accuracy(self, mock_mode_service):
        """Test that execution time measurement is accurate."""
        start_time = time.time()
        result = await mock_mode_service.execute_command(
            device_id="device-001",
            command="GET_STATUS",
            parameters={}
        )
        actual_elapsed_ms = int((time.time() - start_time) * 1000)
        
        # Measured time should be close to actual elapsed time
        # Allow 50ms margin for overhead
        assert abs(result["execution_time_ms"] - actual_elapsed_ms) < 50
    
    @pytest.mark.asyncio
    async def test_validate_connection_measures_response_time(self, mock_mode_service):
        """
        Test that validate_connection measures and includes response time.
        Validates: Requirements 5.4
        """
        result = await mock_mode_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        # Should include response_time_ms in result
        assert "response_time_ms" in result
        assert isinstance(result["response_time_ms"], int)
        assert result["response_time_ms"] > 0
    
    # Test structured logging
    
    @pytest.mark.asyncio
    async def test_execute_command_logs_start(self, mock_mode_service, caplog):
        """
        Test that execute_command logs command execution start.
        Validates: Requirements 5.4
        """
        with caplog.at_level(logging.INFO):
            await mock_mode_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
        
        # Should log execution start
        assert any("Executing command" in record.message for record in caplog.records)
        
        # Check log contains device_id
        log_record = next(r for r in caplog.records if "Executing command" in r.message)
        assert hasattr(log_record, "device_id")
        assert log_record.device_id == "device-001"
    
    @pytest.mark.asyncio
    async def test_execute_command_logs_success(self, mock_mode_service, caplog):
        """
        Test that execute_command logs successful execution.
        Validates: Requirements 5.4
        """
        with caplog.at_level(logging.INFO):
            await mock_mode_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
        
        # Should log successful execution
        assert any("executed successfully" in record.message for record in caplog.records)
        
        # Check log contains execution_time_ms
        log_record = next(r for r in caplog.records if "executed successfully" in r.message)
        assert hasattr(log_record, "execution_time_ms")
        assert log_record.execution_time_ms > 0
    
    @pytest.mark.asyncio
    async def test_execute_command_logs_connection_failure(self, caplog):
        """
        Test that execute_command logs connection failures.
        Validates: Requirements 5.4
        """
        # Create service with high failure rate
        service = DeviceService(use_mock=True)
        service.implementation = MockDeviceService(failure_rate=1.0)  # 100% failure
        
        with caplog.at_level(logging.ERROR):
            with pytest.raises(ConnectionError):
                await service.execute_command(
                    device_id="device-001",
                    command="READ_SENSOR",
                    parameters={'0': 'temperature'}
                )
        
        # Should log connection failure
        assert any("connection failed" in record.message.lower() for record in caplog.records)
        
        # Check log contains error details
        log_record = next(r for r in caplog.records if "connection failed" in r.message.lower())
        assert hasattr(log_record, "error_code")
        assert log_record.error_code == "CONNECTION_FAILED"
    
    @pytest.mark.asyncio
    async def test_validate_connection_logs_validation(self, mock_mode_service, caplog):
        """
        Test that validate_connection logs validation attempts.
        Validates: Requirements 5.4
        """
        with caplog.at_level(logging.INFO):
            await mock_mode_service.validate_connection(
                device_id="device-001",
                host="192.168.1.100",
                port=23
            )
        
        # Should log validation start
        assert any("Validating device connection" in record.message for record in caplog.records)
        
        # Should log validation completion
        assert any("validation completed" in record.message for record in caplog.records)
    
    # Test request routing
    
    @pytest.mark.asyncio
    async def test_execute_command_routes_to_mock(self):
        """
        Test that execute_command routes to mock implementation.
        Validates: Requirements 3.1
        """
        # Create service with 0% failure rate for reliable testing
        service = DeviceService(use_mock=True)
        service.implementation = MockDeviceService(failure_rate=0.0)
        
        # Mock implementation should return data without TCP connection
        result = await service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters={'0': 'temperature'}
        )
        
        # Should get mock response
        assert "temperature" in result
        assert result["execution_time_ms"] >= 95  # Mock delay
    
    @pytest.mark.asyncio
    async def test_validate_connection_routes_to_mock(self, mock_mode_service):
        """
        Test that validate_connection routes to mock implementation.
        Validates: Requirements 3.1
        """
        result = await mock_mode_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        # Mock always returns connected=True
        assert result["connected"] is True
    
    @pytest.mark.asyncio
    async def test_execute_command_routes_to_real_raises_device_not_found(
        self, production_mode_service
    ):
        """
        Test that execute_command routes to real implementation.
        Real implementation should raise ValueError when device is not registered.
        """
        with pytest.raises(ValueError) as exc_info:
            await production_mode_service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
        
        assert "not found in registry" in str(exc_info.value)
    
    # Test error handling
    
    @pytest.mark.asyncio
    async def test_execute_command_propagates_connection_error(self):
        """Test that execute_command propagates ConnectionError."""
        service = DeviceService(use_mock=True)
        service.implementation = MockDeviceService(failure_rate=1.0)
        
        with pytest.raises(ConnectionError) as exc_info:
            await service.execute_command(
                device_id="device-001",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
        
        assert "Simulated connection failure" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_execute_command_includes_timing_on_error(self, caplog):
        """Test that execution time is logged even on errors."""
        service = DeviceService(use_mock=True)
        service.implementation = MockDeviceService(failure_rate=1.0)
        
        with caplog.at_level(logging.ERROR):
            with pytest.raises(ConnectionError):
                await service.execute_command(
                    device_id="device-001",
                    command="READ_SENSOR",
                    parameters={'0': 'temperature'}
                )
        
        # Should log execution time even on failure
        log_record = next(r for r in caplog.records if "connection failed" in r.message.lower())
        assert hasattr(log_record, "execution_time_ms")
        assert log_record.execution_time_ms > 0
    
    @pytest.mark.asyncio
    async def test_validate_connection_handles_exceptions_gracefully(self):
        """Test that validate_connection returns error dict instead of raising."""
        service = DeviceService(use_mock=True)
        
        # Mock implementation to raise exception
        async def failing_validate(*args, **kwargs):
            raise Exception("Test error")
        
        service.implementation.validate_connection = failing_validate
        
        # Should not raise, but return error response
        result = await service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        assert result["connected"] is False
        assert "error" in result
        assert "Test error" in result["error"]
    
    # Test response format consistency
    
    @pytest.mark.asyncio
    async def test_execute_command_preserves_device_response(self, mock_mode_service):
        """Test that execute_command preserves all device response fields."""
        result = await mock_mode_service.execute_command(
            device_id="device-001",
            command="READ_SENSOR",
            parameters={'0': 'temperature', '1': 'humidity'}
        )
        
        # Should preserve all mock response fields
        assert "temperature" in result
        assert "humidity" in result
        assert "timestamp" in result
        
        # Should add execution_time_ms
        assert "execution_time_ms" in result
    
    @pytest.mark.asyncio
    async def test_validate_connection_returns_consistent_format(self, mock_mode_service):
        """Test that validate_connection returns consistent response format."""
        result = await mock_mode_service.validate_connection(
            device_id="device-001",
            host="192.168.1.100",
            port=23
        )
        
        # Should have required fields
        assert "device_id" in result
        assert "connected" in result
        assert "response_time_ms" in result
        
        # device_id should match input
        assert result["device_id"] == "device-001"
    
    # Test configuration handling
    
    def test_initialization_with_custom_timeout(self):
        """Test that DeviceService accepts custom TCP timeout."""
        service = DeviceService(use_mock=False, tcp_timeout=60)
        
        assert service.tcp_timeout == 60
        assert service.implementation.tcp_timeout == 60
    
    def test_initialization_logs_mode(self, caplog):
        """Test that DeviceService logs initialization mode."""
        with caplog.at_level(logging.INFO):
            service_mock = DeviceService(use_mock=True)
            service_prod = DeviceService(use_mock=False)
        
        # Should log mock mode initialization
        assert any("MOCK mode" in record.message for record in caplog.records)
        
        # Should log production mode initialization
        assert any("PRODUCTION mode" in record.message for record in caplog.records)
    
    # Test concurrent operations
    
    @pytest.mark.asyncio
    async def test_concurrent_execute_commands(self, mock_mode_service):
        """
        Test that multiple commands can be executed concurrently.
        Validates: Requirements 12.5
        """
        # Execute 5 commands concurrently
        tasks = [
            mock_mode_service.execute_command(
                device_id=f"device-{i:03d}",
                command="READ_SENSOR",
                parameters={'0': 'temperature'}
            )
            for i in range(5)
        ]
        
        results = await asyncio.gather(*tasks)
        
        # All should succeed
        assert len(results) == 5
        for result in results:
            assert "temperature" in result
            assert "execution_time_ms" in result
    
    @pytest.mark.asyncio
    async def test_concurrent_validations(self, mock_mode_service):
        """Test that multiple validations can run concurrently."""
        # Execute 5 validations concurrently
        tasks = [
            mock_mode_service.validate_connection(
                device_id=f"device-{i:03d}",
                host="192.168.1.100",
                port=23
            )
            for i in range(5)
        ]
        
        results = await asyncio.gather(*tasks)
        
        # All should succeed
        assert len(results) == 5
        for result in results:
            assert result["connected"] is True
            assert "response_time_ms" in result
