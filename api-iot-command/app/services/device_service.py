"""
Device service implementations for the Device Agent API.

This module provides both mock and real device service implementations.
The mock service simulates IoT device responses for development and testing,
while the real service handles actual TCP/Telnet communication.
"""

import asyncio
import random
import time
import logging
from typing import Dict, Any, List, Optional, Union
from datetime import datetime

# Get logger for this module
logger = logging.getLogger(__name__)


class MockDeviceService:
    """
    Simulates IoT device responses for development and testing.
    
    This service provides realistic mock responses without requiring actual
    device connections. It simulates response times, generates appropriate
    mock data based on command types, and includes random failure simulation
    for testing error handling paths.
    
    Validates: Requirements 3.1, 3.2, 3.4, 3.5
    """
    
    def __init__(self, failure_rate: float = 0.05):
        """
        Initialize the mock device service.
        
        Args:
            failure_rate: Probability of simulated failures (default: 0.05 = 5%)
        """
        self.failure_rate = failure_rate
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Simulates device command execution with realistic behavior.
        
        This method:
        - Adds realistic delay between 100-500ms (Requirement 3.4)
        - Generates mock responses based on command type (Requirement 3.5)
        - Simulates occasional failures (5% rate) for testing error paths
        
        Args:
            device_id: Unique device identifier
            command: Command name (uppercase)
            parameters: List of command parameters
        
        Returns:
            Dict containing mock device response data
        
        Raises:
            ConnectionError: Simulated connection failure (5% probability)
        
        Validates: Requirements 3.2, 3.4, 3.5
        """
        # Simulate realistic response time between 100-500ms
        delay = random.uniform(0.1, 0.5)
        await asyncio.sleep(delay)
        
        # Simulate 5% random failure for testing error paths
        if random.random() < self.failure_rate:
            raise ConnectionError(
                f"Simulated connection failure for device {device_id}"
            )
        
        # Generate mock response based on command type
        return self._generate_mock_response(device_id, command, parameters)
    
    async def validate_connection(
        self, 
        device_id: str, 
        host: str, 
        port: int
    ) -> bool:
        """
        Simulates device connection validation.
        
        In mock mode, this always returns True to simulate successful
        connectivity. A small delay is added for realism.
        
        Args:
            device_id: Unique device identifier
            host: Device IP address (ignored in mock mode)
            port: Device TCP port (ignored in mock mode)
        
        Returns:
            True (always successful in mock mode)
        
        Validates: Requirements 3.2
        """
        # Add small delay for realism
        await asyncio.sleep(random.uniform(0.05, 0.15))
        return True
    
    def _generate_mock_response(
        self, 
        device_id: str,
        command: str, 
        parameters: List[str]
    ) -> Dict[str, Any]:
        """
        Generates realistic mock responses based on command type.
        
        This method returns mock data that matches the structure of real
        device responses, ensuring that the mock mode can be used for
        realistic development and testing.
        
        Args:
            device_id: Unique device identifier
            command: Command name (uppercase)
            parameters: List of command parameters
        
        Returns:
            Dict with mock response data matching real device format
        
        Validates: Requirements 3.5
        """
        # Handle READ_SENSOR commands
        if command == "READ_SENSOR":
            return self._generate_sensor_response(parameters)
        
        # Handle SET_VALVE commands
        elif command == "SET_VALVE":
            return self._generate_valve_response(parameters)
        
        # Handle GET_STATUS commands
        elif command == "GET_STATUS":
            return self._generate_status_response(device_id)
        
        # Handle SET_CONFIG commands
        elif command == "SET_CONFIG":
            return self._generate_config_response(parameters)
        
        # Handle RESET commands
        elif command == "RESET":
            return self._generate_reset_response(device_id)
        
        # Generic response for unknown commands
        else:
            return {
                "command": command,
                "status": "executed",
                "parameters": parameters,
                "timestamp": datetime.utcnow().isoformat()
            }
    
    def _generate_sensor_response(self, parameters: List[str]) -> Dict[str, Any]:
        """
        Generates mock sensor reading responses.
        
        Args:
            parameters: Sensor types to read (e.g., ["temperature", "humidity"])
        
        Returns:
            Dict with mock sensor readings
        """
        response: Dict[str, Any] = {}
        
        for param in parameters:
            param_lower = param.lower()
            
            if param_lower == "temperature":
                # Realistic temperature range: 15-35°C
                response["temperature"] = round(random.uniform(15.0, 35.0), 1)
            
            elif param_lower == "humidity":
                # Realistic humidity range: 30-90%
                response["humidity"] = round(random.uniform(30.0, 90.0), 1)
            
            elif param_lower == "pressure":
                # Realistic pressure range: 980-1040 hPa
                response["pressure"] = round(random.uniform(980.0, 1040.0), 1)
            
            elif param_lower == "soil_moisture":
                # Soil moisture percentage: 0-100%
                response["soil_moisture"] = round(random.uniform(0.0, 100.0), 1)
            
            elif param_lower == "light":
                # Light intensity in lux: 0-100000
                response["light"] = round(random.uniform(0.0, 100000.0), 0)
            
            else:
                # Generic sensor value
                response[param_lower] = round(random.uniform(0.0, 100.0), 2)
        
        # Add timestamp
        response["timestamp"] = datetime.utcnow().isoformat()
        
        return response
    
    def _generate_valve_response(self, parameters: List[str]) -> Dict[str, Any]:
        """
        Generates mock valve control responses.
        
        Args:
            parameters: Valve control parameters (e.g., ["open"] or ["close"])
        
        Returns:
            Dict with valve status
        """
        action = parameters[0].lower() if parameters else "unknown"
        valve_id = parameters[1] if len(parameters) > 1 else "valve-001"
        
        return {
            "valve_id": valve_id,
            "status": action,
            "position": 100 if action == "open" else 0,
            "timestamp": datetime.utcnow().isoformat()
        }
    
    def _generate_status_response(self, device_id: str) -> Dict[str, Any]:
        """
        Generates mock device status response.
        
        Args:
            device_id: Unique device identifier
        
        Returns:
            Dict with device status information
        """
        timestamp = datetime.utcnow().isoformat()
        return {
            "device_id": device_id,
            "status": "online",
            "uptime_seconds": random.randint(0, 86400),
            "firmware_version": "1.2.3",
            "last_communication": timestamp,
            "timestamp": timestamp
        }
    
    def _generate_config_response(self, parameters: List[str]) -> Dict[str, Any]:
        """
        Generates mock configuration update response.
        
        Args:
            parameters: Configuration parameters
        
        Returns:
            Dict with configuration update confirmation
        """
        config_updates = {}
        
        # Parse key-value pairs from parameters
        for i in range(0, len(parameters), 2):
            if i + 1 < len(parameters):
                key = parameters[i]
                value = parameters[i + 1]
                config_updates[key] = value
        
        return {
            "status": "configured",
            "updated_parameters": config_updates,
            "timestamp": datetime.utcnow().isoformat()
        }
    
    def _generate_reset_response(self, device_id: str) -> Dict[str, Any]:
        """
        Generates mock device reset response.
        
        Args:
            device_id: Unique device identifier
        
        Returns:
            Dict with reset confirmation
        """
        return {
            "device_id": device_id,
            "status": "reset_complete",
            "timestamp": datetime.utcnow().isoformat()
        }



class RealDeviceService:
    """
    Handles real TCP/Telnet communication with IoT devices.
    
    This service establishes actual TCP connections to physical devices,
    sends commands, and parses responses. It uses TCPClient for asynchronous
    communication and maintains a device registry for device_id to host:port
    mapping.
    
    Validates: Requirements 3.3, 10.1, 10.2
    """
    
    def __init__(self, tcp_timeout: int = 30):
        """
        Initialize the real device service.
        
        Args:
            tcp_timeout: TCP command timeout in seconds
        """
        self.tcp_timeout = tcp_timeout
        
        # Import TCPClient here to avoid circular imports
        from app.utils.tcp_client import TCPClient
        self.tcp_client = TCPClient(timeout=tcp_timeout)
        
        # Device registry: device_id -> (host, port)
        # In a production system, this would be loaded from a database
        # or configuration file. For now, it's an in-memory dictionary.
        self.device_registry: Dict[str, tuple[str, int]] = {}
        
        logger.info(
            "RealDeviceService initialized",
            extra={"tcp_timeout": tcp_timeout}
        )
    
    def register_device(self, device_id: str, host: str, port: int) -> None:
        """
        Register a device in the device registry.
        
        Args:
            device_id: Unique device identifier
            host: Device IP address or hostname
            port: Device TCP port
        """
        self.device_registry[device_id] = (host, port)
        logger.info(
            f"Device registered",
            extra={
                "device_id": device_id,
                "host": host,
                "port": port
            }
        )
    
    def _resolve_device(self, device_id: str) -> tuple[str, int]:
        """
        Resolve device_id to host and port.
        
        Args:
            device_id: Unique device identifier
        
        Returns:
            Tuple of (host, port)
        
        Raises:
            ValueError: If device_id is not registered
        """
        if device_id not in self.device_registry:
            raise ValueError(
                f"Device {device_id} not found in registry. "
                f"Please register the device first or provide host/port in request."
            )
        
        return self.device_registry[device_id]
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: List[str],
        host: Optional[str] = None,
        port: Optional[int] = None
    ) -> Dict[str, Any]:
        """
        Executes command on real device via TCP.
        
        This method:
        1. Resolves device_id to host:port from registry OR uses provided host/port
        2. Formats command with parameters
        3. Sends command via TCPClient
        4. Parses device response into structured data
        5. Handles TCP errors and timeouts
        
        Args:
            device_id: Unique device identifier
            command: Command name
            parameters: Command parameters
            host: Device IP address (optional, uses registry if not provided)
            port: Device TCP port (optional, uses registry if not provided)
        
        Returns:
            Dict with device response data
        
        Raises:
            ValueError: If device_id is not registered and host/port not provided
            ConnectionError: If TCP connection fails
            asyncio.TimeoutError: If command execution times out
        
        Validates: Requirements 3.3, 10.1, 10.2
        """
        logger.info(
            f"Executing command on real device",
            extra={
                "device_id": device_id,
                "command": command,
                "parameters": parameters
            }
        )
        
        try:
            # Resolve device_id to host:port
            # If host/port provided in request, use them (fallback)
            # Otherwise, try to resolve from registry
            if host and port:
                logger.debug(
                    f"Using host/port from request",
                    extra={
                        "device_id": device_id,
                        "host": host,
                        "port": port
                    }
                )
            else:
                host, port = self._resolve_device(device_id)
                logger.debug(
                    f"Resolved device from registry",
                    extra={
                        "device_id": device_id,
                        "host": host,
                        "port": port
                    }
                )
            
            # Send command via TCP client
            # TCPClient.send_command accepts command and *parameters
            response_str = await self.tcp_client.send_command(
                host, port, command, *parameters
            )
            
            logger.debug(
                f"Received response from device",
                extra={
                    "device_id": device_id,
                    "response_length": len(response_str)
                }
            )
            
            # Parse response into structured data
            parsed_response = self._parse_response(response_str, command)
            
            logger.info(
                f"Command executed successfully on real device",
                extra={
                    "device_id": device_id,
                    "command": command
                }
            )
            
            return parsed_response
            
        except ValueError as e:
            # Device not registered
            logger.error(
                f"Device not found in registry",
                extra={
                    "device_id": device_id,
                    "error": str(e)
                }
            )
            raise
            
        except ConnectionError as e:
            # TCP connection failed
            logger.error(
                f"TCP connection failed",
                extra={
                    "device_id": device_id,
                    "error": str(e)
                },
                exc_info=True
            )
            raise
            
        except asyncio.TimeoutError as e:
            # Command timeout
            logger.error(
                f"TCP command timeout",
                extra={
                    "device_id": device_id,
                    "timeout": self.tcp_timeout
                },
                exc_info=True
            )
            raise
            
        except Exception as e:
            # Unexpected error
            logger.error(
                f"Unexpected error during TCP command execution",
                extra={
                    "device_id": device_id,
                    "error": str(e)
                },
                exc_info=True
            )
            raise
    
    async def validate_connection(
        self, 
        device_id: str, 
        host: str, 
        port: int
    ) -> bool:
        """
        Validates device connectivity via TCP.
        
        This method attempts to establish a TCP connection to the device
        and immediately closes it. If host/port are not provided, it
        attempts to resolve them from the device registry.
        
        Args:
            device_id: Unique device identifier
            host: Device IP address (optional if device is registered)
            port: Device TCP port (optional if device is registered)
        
        Returns:
            True if device is reachable, False otherwise
        
        Validates: Requirements 3.3, 11.1, 11.5
        """
        logger.info(
            f"Validating connection to real device",
            extra={
                "device_id": device_id,
                "host": host,
                "port": port
            }
        )
        
        try:
            # If host/port not provided, try to resolve from registry
            if not host or not port:
                try:
                    host, port = self._resolve_device(device_id)
                    logger.debug(
                        f"Resolved device from registry",
                        extra={
                            "device_id": device_id,
                            "host": host,
                            "port": port
                        }
                    )
                except ValueError:
                    logger.warning(
                        f"Device not in registry and no host/port provided",
                        extra={"device_id": device_id}
                    )
                    return False
            
            # Test connection using TCPClient
            connected = await self.tcp_client.test_connection(host, port)
            
            logger.info(
                f"Connection validation result",
                extra={
                    "device_id": device_id,
                    "host": host,
                    "port": port,
                    "connected": connected
                }
            )
            
            return connected
            
        except Exception as e:
            logger.warning(
                f"Connection validation failed with exception",
                extra={
                    "device_id": device_id,
                    "error": str(e)
                }
            )
            return False
    
    def _parse_response(self, response_str: str, command: str) -> Dict[str, Any]:
        """
        Parse device response string into structured data.
        
        This method attempts to parse the device response into a structured
        dictionary. The parsing strategy depends on the response format:
        
        1. JSON format: If response is valid JSON, parse it directly
        2. Key-value format: Parse "key1=value1 key2=value2" format
        3. Simple value: Return as single "value" field
        4. Empty response: Return empty dict with status
        
        Args:
            response_str: Raw response string from device
            command: Command that was executed (for context)
        
        Returns:
            Dict with parsed response data
        
        Validates: Requirements 10.1
        """
        import json
        from typing import Union
        
        # Handle empty response
        if not response_str or not response_str.strip():
            logger.warning(
                f"Empty response from device",
                extra={"command": command}
            )
            return {
                "status": "no_response",
                "raw_response": response_str
            }
        
        response_str = response_str.strip()
        
        # Try to parse as JSON (but only if it's a dict)
        try:
            parsed_json = json.loads(response_str)
            # Only return if it's a dict, not a list or primitive
            if isinstance(parsed_json, dict):
                logger.debug(f"Parsed response as JSON")
                return parsed_json
        except json.JSONDecodeError:
            pass
        
        # Try to parse as key=value pairs
        if "=" in response_str:
            try:
                parsed: Dict[str, Any] = {}
                pairs = response_str.split()
                for pair in pairs:
                    if "=" in pair:
                        key, value_str = pair.split("=", 1)
                        # Try to convert to number if possible
                        parsed_value: Union[int, float, str]
                        try:
                            parsed_value = float(value_str)
                            if parsed_value.is_integer():
                                parsed_value = int(parsed_value)
                        except ValueError:
                            parsed_value = value_str
                        parsed[key] = parsed_value
                
                if parsed:
                    logger.debug(f"Parsed response as key=value pairs")
                    return parsed
            except Exception as e:
                logger.debug(f"Failed to parse as key=value: {e}")
        
        # Try to parse as space-separated values
        parts = response_str.split()
        if len(parts) > 1:
            # Multiple values - return as list
            logger.debug(f"Parsed response as space-separated values")
            return {
                "values": parts,
                "raw_response": response_str
            }
        
        # Single value - try to convert to number
        try:
            numeric_value: Union[int, float] = float(response_str)
            if numeric_value.is_integer():
                numeric_value = int(numeric_value)
            logger.debug(f"Parsed response as numeric value")
            return {"value": numeric_value}
        except ValueError:
            pass
        
        # Return as simple string value
        logger.debug(f"Returning response as string value")
        return {
            "value": response_str,
            "raw_response": response_str
        }


class DeviceService:
    """
    Orchestrates device communication with factory pattern.
    
    This service acts as the main entry point for device operations,
    routing requests to either mock or real implementations based on
    configuration. It provides:
    - Factory pattern for implementation selection
    - Execution time measurement
    - Structured logging for all operations
    - Consistent error handling
    
    Validates: Requirements 3.1, 5.4
    """
    
    def __init__(self, use_mock: bool = True, tcp_timeout: int = 30):
        """
        Initialize the device service orchestrator.
        
        Args:
            use_mock: If True, use mock implementation; if False, use real TCP
            tcp_timeout: TCP timeout in seconds (for real implementation)
        """
        self.use_mock = use_mock
        self.tcp_timeout = tcp_timeout
        
        # Factory pattern: select implementation based on configuration
        self.implementation: Union[MockDeviceService, RealDeviceService]
        if use_mock:
            self.implementation = MockDeviceService()
            logger.info("DeviceService initialized in MOCK mode")
        else:
            self.implementation = RealDeviceService(tcp_timeout=tcp_timeout)
            logger.info(
                "DeviceService initialized in PRODUCTION mode",
                extra={"tcp_timeout": tcp_timeout}
            )
    
    async def execute_command(
        self, 
        device_id: str, 
        command: str, 
        parameters: Dict[str, str],
        host: Optional[str] = None,
        port: Optional[int] = None
    ) -> Dict[str, Any]:
        """
        Executes command on device with timing and logging.
        
        This method:
        - Routes to appropriate implementation (mock/real)
        - Converts parameter dictionary to list for TCP transmission
        - Measures execution time
        - Logs all operations with structured logging
        - Handles errors consistently
        
        Args:
            device_id: Unique device identifier
            command: Command name
            parameters: Command parameters as key-value dictionary
            host: Device IP address (optional, for real mode fallback)
            port: Device TCP port (optional, for real mode fallback)
        
        Returns:
            Dict containing:
                - Device response data
                - execution_time_ms: Command execution time in milliseconds
        
        Raises:
            ConnectionError: Device connection failed
            TimeoutError: Command execution timeout
            Exception: Other unexpected errors
        
        Validates: Requirements 3.1, 5.4
        """
        # Convert parameters dictionary to list of values for TCP transmission
        # The order should match the command schema, but for now we just use values
        param_list = list(parameters.values()) if parameters else []
        
        # Log command execution start
        logger.info(
            f"Executing command on device",
            extra={
                "device_id": device_id,
                "command": command,
                "parameters": parameters,
                "param_list": param_list,
                "mock_mode": self.use_mock
            }
        )
        
        # Measure execution time
        start_time = time.time()
        
        try:
            # Route to appropriate implementation
            # For real mode, pass host/port for fallback support
            if self.use_mock:
                result = await self.implementation.execute_command(
                    device_id=device_id,
                    command=command,
                    parameters=param_list
                )
            else:
                # Type narrowing: we know implementation is RealDeviceService here
                assert isinstance(self.implementation, RealDeviceService)
                result = await self.implementation.execute_command(
                    device_id=device_id,
                    command=command,
                    parameters=param_list,
                    host=host,
                    port=port
                )
            
            # Calculate execution time
            execution_time_ms = int((time.time() - start_time) * 1000)
            
            # Add execution time to result
            result["execution_time_ms"] = execution_time_ms
            
            # Log successful execution
            logger.info(
                f"Command executed successfully",
                extra={
                    "device_id": device_id,
                    "command": command,
                    "execution_time_ms": execution_time_ms,
                    "mock_mode": self.use_mock
                }
            )
            
            return result
            
        except ConnectionError as e:
            # Calculate execution time even for failures
            execution_time_ms = int((time.time() - start_time) * 1000)
            
            # Log connection failure
            logger.error(
                f"Device connection failed",
                extra={
                    "device_id": device_id,
                    "command": command,
                    "execution_time_ms": execution_time_ms,
                    "error_code": "CONNECTION_FAILED",
                    "error_message": str(e)
                },
                exc_info=True
            )
            raise
            
        except asyncio.TimeoutError as e:
            # Calculate execution time
            execution_time_ms = int((time.time() - start_time) * 1000)
            
            # Log timeout
            logger.error(
                f"Command execution timeout",
                extra={
                    "device_id": device_id,
                    "command": command,
                    "execution_time_ms": execution_time_ms,
                    "error_code": "DEVICE_TIMEOUT",
                    "timeout_seconds": self.tcp_timeout
                },
                exc_info=True
            )
            raise
            
        except Exception as e:
            # Calculate execution time
            execution_time_ms = int((time.time() - start_time) * 1000)
            
            # Log unexpected error
            logger.error(
                f"Unexpected error during command execution",
                extra={
                    "device_id": device_id,
                    "command": command,
                    "execution_time_ms": execution_time_ms,
                    "error_code": "INTERNAL_ERROR",
                    "error_message": str(e)
                },
                exc_info=True
            )
            raise
    
    async def validate_connection(
        self, 
        device_id: str, 
        host: str, 
        port: int
    ) -> Dict[str, Any]:
        """
        Validates device connectivity with timing and logging.
        
        This method:
        - Routes to appropriate implementation (mock/real)
        - Measures response time
        - Logs validation attempts
        - Returns consistent response format
        
        Args:
            device_id: Unique device identifier
            host: Device IP address
            port: Device TCP port
        
        Returns:
            Dict containing:
                - device_id: Device identifier
                - connected: Boolean connectivity status
                - response_time_ms: Validation response time in milliseconds
                - error: Optional error message if validation failed
        
        Validates: Requirements 3.1, 5.4
        """
        # Log validation start
        logger.info(
            f"Validating device connection",
            extra={
                "device_id": device_id,
                "host": host,
                "port": port,
                "mock_mode": self.use_mock
            }
        )
        
        # Measure response time
        start_time = time.time()
        
        try:
            # Route to appropriate implementation
            connected = await self.implementation.validate_connection(
                device_id=device_id,
                host=host,
                port=port
            )
            
            # Calculate response time
            response_time_ms = int((time.time() - start_time) * 1000)
            
            # Log validation result
            logger.info(
                f"Connection validation completed",
                extra={
                    "device_id": device_id,
                    "connected": connected,
                    "response_time_ms": response_time_ms,
                    "mock_mode": self.use_mock
                }
            )
            
            return {
                "device_id": device_id,
                "connected": connected,
                "response_time_ms": response_time_ms
            }
            
        except Exception as e:
            # Calculate response time
            response_time_ms = int((time.time() - start_time) * 1000)
            
            # Log validation failure
            logger.warning(
                f"Connection validation failed",
                extra={
                    "device_id": device_id,
                    "response_time_ms": response_time_ms,
                    "error_message": str(e)
                }
            )
            
            # Return failure response (don't raise exception)
            return {
                "device_id": device_id,
                "connected": False,
                "response_time_ms": response_time_ms,
                "error": str(e)
            }
    
    def get_mode(self) -> str:
        """
        Get current operation mode.
        
        Returns:
            "mock" or "production"
        """
        return "mock" if self.use_mock else "production"
