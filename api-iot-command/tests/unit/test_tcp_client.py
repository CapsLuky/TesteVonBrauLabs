"""
Unit tests for TCPClient class.

Tests cover:
- Command formatting with various parameters
- Response parsing with \r terminator
- Timeout handling
- Connection cleanup
- Error handling
"""

import pytest
import asyncio
from unittest.mock import AsyncMock, MagicMock, patch
from app.utils.tcp_client import TCPClient


class TestTCPClientCommandFormatting:
    """Test command formatting functionality."""
    
    def test_format_command_no_parameters(self):
        """Test command formatting without parameters."""
        client = TCPClient()
        result = client._format_command("STATUS")
        assert result == "STATUS\r"
    
    def test_format_command_single_parameter(self):
        """Test command formatting with single parameter."""
        client = TCPClient()
        result = client._format_command("READ_SENSOR", "temperature")
        assert result == "READ_SENSOR temperature\r"
    
    def test_format_command_multiple_parameters(self):
        """Test command formatting with multiple parameters."""
        client = TCPClient()
        result = client._format_command("READ_SENSOR", "temperature", "humidity", "pressure")
        assert result == "READ_SENSOR temperature humidity pressure\r"
    
    def test_format_command_with_special_characters(self):
        """Test command formatting with special characters in parameters."""
        client = TCPClient()
        result = client._format_command("SET_VALUE", "param-1", "value_2")
        assert result == "SET_VALUE param-1 value_2\r"
    
    def test_format_command_always_ends_with_terminator(self):
        """Test that all formatted commands end with \r."""
        client = TCPClient()
        
        test_cases = [
            ("CMD",),
            ("CMD", "p1"),
            ("CMD", "p1", "p2", "p3"),
        ]
        
        for args in test_cases:
            result = client._format_command(*args)
            assert result.endswith("\r"), f"Command {result} should end with \\r"


class TestTCPClientSendCommand:
    """Test send_command functionality."""
    
    @pytest.mark.asyncio
    async def test_send_command_success(self):
        """Test successful command execution."""
        client = TCPClient(timeout=30)
        
        # Mock reader and writer
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        # Mock response reading
        async def mock_read_until_terminator(reader):
            return "OK"
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            with patch.object(client, '_read_until_terminator', side_effect=mock_read_until_terminator):
                response = await client.send_command("192.168.1.100", 23, "STATUS")
                
                assert response == "OK"
                mock_writer.write.assert_called_once()
                mock_writer.drain.assert_called_once()
                mock_writer.close.assert_called_once()
    
    @pytest.mark.asyncio
    async def test_send_command_with_parameters(self):
        """Test command execution with parameters."""
        client = TCPClient(timeout=30)
        
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        async def mock_read_until_terminator(reader):
            return "temperature:25.5,humidity:60.2"
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            with patch.object(client, '_read_until_terminator', side_effect=mock_read_until_terminator):
                response = await client.send_command(
                    "192.168.1.100", 
                    23, 
                    "READ_SENSOR", 
                    "temperature", 
                    "humidity"
                )
                
                assert response == "temperature:25.5,humidity:60.2"
                
                # Verify command was formatted correctly
                written_data = mock_writer.write.call_args[0][0]
                assert written_data == b"READ_SENSOR temperature humidity\r"
    
    @pytest.mark.asyncio
    async def test_send_command_timeout(self):
        """Test timeout handling during command execution."""
        client = TCPClient(timeout=1)
        
        # Mock connection that times out
        async def slow_connection(*args, **kwargs):
            await asyncio.sleep(2)
            return AsyncMock(), AsyncMock()
        
        with patch('asyncio.open_connection', side_effect=slow_connection):
            with pytest.raises(asyncio.TimeoutError) as exc_info:
                await client.send_command("192.168.1.100", 23, "STATUS")
            
            assert "did not respond within" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_send_command_connection_refused(self):
        """Test handling of connection refused error."""
        client = TCPClient(timeout=30)
        
        with patch('asyncio.open_connection', side_effect=ConnectionRefusedError("Connection refused")):
            with pytest.raises(ConnectionError) as exc_info:
                await client.send_command("192.168.1.100", 23, "STATUS")
            
            assert "Failed to connect" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_send_command_connection_cleanup_on_success(self):
        """Test that connection is properly closed after successful execution."""
        client = TCPClient(timeout=30)
        
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        async def mock_read_until_terminator(reader):
            return "OK"
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            with patch.object(client, '_read_until_terminator', side_effect=mock_read_until_terminator):
                await client.send_command("192.168.1.100", 23, "STATUS")
                
                # Verify cleanup
                mock_writer.close.assert_called_once()
                mock_writer.wait_closed.assert_called_once()
    
    @pytest.mark.asyncio
    async def test_send_command_connection_cleanup_on_error(self):
        """Test that connection is properly closed even when error occurs."""
        client = TCPClient(timeout=30)
        
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        async def mock_read_error(reader):
            raise ConnectionError("Read failed")
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            with patch.object(client, '_read_until_terminator', side_effect=mock_read_error):
                with pytest.raises(ConnectionError):
                    await client.send_command("192.168.1.100", 23, "STATUS")
                
                # Verify cleanup happened despite error
                mock_writer.close.assert_called_once()
                mock_writer.wait_closed.assert_called_once()


class TestTCPClientReadUntilTerminator:
    """Test response reading functionality."""
    
    @pytest.mark.asyncio
    async def test_read_until_terminator_simple_response(self):
        """Test reading simple response with terminator."""
        client = TCPClient()
        
        # Mock reader that returns "OK\r"
        mock_reader = AsyncMock()
        mock_reader.read = AsyncMock(side_effect=[b"O", b"K", b"\r"])
        
        response = await client._read_until_terminator(mock_reader)
        assert response == "OK"
    
    @pytest.mark.asyncio
    async def test_read_until_terminator_complex_response(self):
        """Test reading complex response with multiple characters."""
        client = TCPClient()
        
        # Mock reader that returns "temperature:25.5\r"
        data = b"temperature:25.5"
        mock_reader = AsyncMock()
        mock_reader.read = AsyncMock(side_effect=[bytes([b]) for b in data] + [b"\r"])
        
        response = await client._read_until_terminator(mock_reader)
        assert response == "temperature:25.5"
    
    @pytest.mark.asyncio
    async def test_read_until_terminator_connection_closed(self):
        """Test handling of connection closed before terminator."""
        client = TCPClient()
        
        # Mock reader that returns empty (connection closed)
        mock_reader = AsyncMock()
        mock_reader.read = AsyncMock(side_effect=[b"O", b"K", b""])
        
        with pytest.raises(ConnectionError) as exc_info:
            await client._read_until_terminator(mock_reader)
        
        assert "Connection closed by device" in str(exc_info.value)
    
    @pytest.mark.asyncio
    async def test_read_until_terminator_stops_at_first_terminator(self):
        """Test that reading stops at first \r terminator."""
        client = TCPClient()
        
        # Mock reader - should stop at first \r
        mock_reader = AsyncMock()
        mock_reader.read = AsyncMock(side_effect=[b"O", b"K", b"\r", b"X", b"Y"])
        
        response = await client._read_until_terminator(mock_reader)
        assert response == "OK"
        # Should have called read 3 times (O, K, \r)
        assert mock_reader.read.call_count == 3


class TestTCPClientTestConnection:
    """Test connection validation functionality."""
    
    @pytest.mark.asyncio
    async def test_test_connection_success(self):
        """Test successful connection validation."""
        client = TCPClient()
        
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            result = await client.test_connection("192.168.1.100", 23)
            
            assert result is True
            mock_writer.close.assert_called_once()
            mock_writer.wait_closed.assert_called_once()
    
    @pytest.mark.asyncio
    async def test_test_connection_timeout(self):
        """Test connection validation with timeout."""
        client = TCPClient()
        
        async def slow_connection(*args, **kwargs):
            await asyncio.sleep(10)
            return AsyncMock(), AsyncMock()
        
        with patch('asyncio.open_connection', side_effect=slow_connection):
            result = await client.test_connection("192.168.1.100", 23)
            
            assert result is False
    
    @pytest.mark.asyncio
    async def test_test_connection_refused(self):
        """Test connection validation with connection refused."""
        client = TCPClient()
        
        with patch('asyncio.open_connection', side_effect=ConnectionRefusedError()):
            result = await client.test_connection("192.168.1.100", 23)
            
            assert result is False
    
    @pytest.mark.asyncio
    async def test_test_connection_cleanup(self):
        """Test that connection is closed after validation."""
        client = TCPClient()
        
        mock_reader = AsyncMock()
        mock_writer = MagicMock(spec=asyncio.StreamWriter)
        
        with patch('asyncio.open_connection', return_value=(mock_reader, mock_writer)):
            await client.test_connection("192.168.1.100", 23)
            
            # Verify connection was closed
            mock_writer.close.assert_called_once()
            mock_writer.wait_closed.assert_called_once()


class TestTCPClientConfiguration:
    """Test TCPClient configuration."""
    
    def test_default_timeout(self):
        """Test default timeout value."""
        client = TCPClient()
        assert client.timeout == 30
    
    def test_custom_timeout(self):
        """Test custom timeout value."""
        client = TCPClient(timeout=60)
        assert client.timeout == 60
    
    def test_timeout_used_in_operations(self):
        """Test that configured timeout is used in operations."""
        client = TCPClient(timeout=5)
        
        # The timeout should be passed to asyncio.wait_for
        # This is implicitly tested in other tests, but we verify the attribute
        assert client.timeout == 5
