"""
TCP/Telnet client for asynchronous communication with IoT devices.

This module provides the TCPClient class for sending commands to IoT devices
via TCP/Telnet protocol using asyncio for asynchronous operations.
"""

import asyncio
import logging
from typing import Optional

logger = logging.getLogger(__name__)


class TCPClient:
    """
    Asynchronous TCP/Telnet client for IoT device communication.
    
    This client handles:
    - Asynchronous TCP connections using asyncio
    - Command formatting with space-separated parameters and \r terminator
    - Response reading until \r terminator
    - Configurable timeout for operations
    - Proper connection cleanup
    
    Attributes:
        timeout (int): Timeout in seconds for TCP operations (default: 30)
    """
    
    def __init__(self, timeout: int = 30):
        """
        Initialize TCPClient with configurable timeout.
        
        Args:
            timeout: Timeout in seconds for TCP operations (default: 30)
        """
        self.timeout = timeout
        logger.debug(f"TCPClient initialized with timeout={timeout}s")
    
    async def send_command(
        self, 
        host: str, 
        port: int, 
        command: str,
        *parameters: str
    ) -> str:
        """
        Send a command to an IoT device and wait for response.
        
        Protocol:
        - Send: "{command} {param1} {param2} ... {paramN}\r"
        - Receive: Read until "\r" terminator
        
        Args:
            host: Device IP address or hostname
            port: Device TCP port
            command: Command name
            *parameters: Variable number of command parameters
        
        Returns:
            Device response string (without \r terminator)
        
        Raises:
            asyncio.TimeoutError: If operation exceeds timeout
            ConnectionError: If connection to device fails
            
        Example:
            >>> client = TCPClient(timeout=30)
            >>> response = await client.send_command(
            ...     "192.168.1.100", 
            ...     23, 
            ...     "READ_SENSOR", 
            ...     "temperature", 
            ...     "humidity"
            ... )
        """
        logger.info(
            f"Sending command to {host}:{port}",
            extra={
                "host": host,
                "port": port,
                "command": command,
                "parameters": parameters
            }
        )
        
        # Format command with parameters
        formatted_command = self._format_command(command, *parameters)
        
        reader: Optional[asyncio.StreamReader] = None
        writer: Optional[asyncio.StreamWriter] = None
        
        try:
            # Establish TCP connection with timeout
            reader, writer = await asyncio.wait_for(
                asyncio.open_connection(host, port),
                timeout=self.timeout
            )
            
            logger.debug(f"Connection established to {host}:{port}")
            
            # Send command with \r terminator
            # At this point, writer is guaranteed to be not None
            assert writer is not None
            assert reader is not None
            
            writer.write(formatted_command.encode())
            await writer.drain()
            
            logger.debug(f"Command sent: {formatted_command.rstrip()}")
            
            # Read response until \r terminator with timeout
            response = await asyncio.wait_for(
                self._read_until_terminator(reader),
                timeout=self.timeout
            )
            
            logger.info(
                f"Command executed successfully",
                extra={
                    "host": host,
                    "port": port,
                    "response_length": len(response)
                }
            )
            
            return response
            
        except asyncio.TimeoutError:
            logger.error(
                f"Timeout while communicating with {host}:{port}",
                extra={"host": host, "port": port, "timeout": self.timeout}
            )
            raise asyncio.TimeoutError(
                f"Device {host}:{port} did not respond within {self.timeout} seconds"
            )
            
        except (ConnectionRefusedError, OSError) as e:
            logger.error(
                f"Connection failed to {host}:{port}: {str(e)}",
                extra={"host": host, "port": port, "error": str(e)}
            )
            raise ConnectionError(
                f"Failed to connect to device {host}:{port}: {str(e)}"
            )
            
        finally:
            # Ensure proper connection cleanup
            if writer is not None:
                try:
                    writer.close()
                    await writer.wait_closed()
                    logger.debug(f"Connection closed to {host}:{port}")
                except Exception as e:
                    logger.warning(
                        f"Error closing connection to {host}:{port}: {str(e)}"
                    )
    
    async def test_connection(self, host: str, port: int) -> bool:
        """
        Test connectivity to an IoT device.
        
        Opens a TCP connection and immediately closes it to verify
        the device is reachable.
        
        Args:
            host: Device IP address or hostname
            port: Device TCP port
        
        Returns:
            True if connection succeeds, False otherwise
            
        Example:
            >>> client = TCPClient()
            >>> is_connected = await client.test_connection("192.168.1.100", 23)
        """
        logger.debug(f"Testing connection to {host}:{port}")
        
        writer: Optional[asyncio.StreamWriter] = None
        
        try:
            # Attempt connection with 5 second timeout
            _, writer = await asyncio.wait_for(
                asyncio.open_connection(host, port),
                timeout=5
            )
            
            logger.info(f"Connection test successful for {host}:{port}")
            return True
            
        except (asyncio.TimeoutError, ConnectionRefusedError, OSError) as e:
            logger.debug(
                f"Connection test failed for {host}:{port}: {str(e)}",
                extra={"host": host, "port": port, "error": str(e)}
            )
            return False
            
        finally:
            # Ensure connection is closed immediately
            if writer is not None:
                try:
                    writer.close()
                    await writer.wait_closed()
                except Exception as e:
                    logger.warning(
                        f"Error closing test connection to {host}:{port}: {str(e)}"
                    )
    
    def _format_command(self, command: str, *parameters: str) -> str:
        """
        Format command with parameters and terminator.
        
        Format: "{command} {param1} {param2} ... {paramN}\r"
        
        Args:
            command: Command name
            *parameters: Variable number of command parameters
        
        Returns:
            Formatted command string with \r terminator
            
        Example:
            >>> client = TCPClient()
            >>> client._format_command("READ_SENSOR", "temperature", "humidity")
            'READ_SENSOR temperature humidity\r'
        """
        if parameters:
            # Join command and parameters with spaces
            formatted = f"{command} {' '.join(parameters)}\r"
        else:
            # Command only, no parameters
            formatted = f"{command}\r"
        
        return formatted
    
    async def _read_until_terminator(self, reader: asyncio.StreamReader) -> str:
        """
        Read data from stream until \r terminator is found.
        
        Args:
            reader: AsyncIO stream reader
        
        Returns:
            Data read from stream (without \r terminator)
        
        Raises:
            ConnectionError: If connection is closed before terminator
            
        Example:
            >>> response = await self._read_until_terminator(reader)
        """
        buffer = b""
        
        while True:
            # Read one byte at a time
            chunk = await reader.read(1)
            
            if not chunk:
                # Connection closed without terminator
                raise ConnectionError(
                    "Connection closed by device before receiving terminator"
                )
            
            if chunk == b"\r":
                # Terminator found, return accumulated data
                break
            
            buffer += chunk
        
        # Decode and return response
        response = buffer.decode('utf-8', errors='replace')
        return response
