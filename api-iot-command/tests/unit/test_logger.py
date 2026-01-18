"""
Unit tests for structured JSON logging.
"""

import json
import logging
import pytest
from io import StringIO
from app.utils.logger import JSONFormatter, setup_logging, get_logger


class TestJSONFormatter:
    """Tests for JSONFormatter class."""
    
    def test_json_formatter_basic_fields(self):
        """Test that JSON formatter includes basic fields."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.INFO,
            pathname="test.py",
            lineno=1,
            msg="Test message",
            args=(),
            exc_info=None,
            func="test_func"
        )
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        assert "timestamp" in log_data
        assert log_data["level"] == "INFO"
        assert log_data["message"] == "Test message"
        assert log_data["module"] == "test"
        assert log_data["function"] == "test_func"
    
    def test_json_formatter_with_device_id(self):
        """Test that JSON formatter includes device_id from extra."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.INFO,
            pathname="test.py",
            lineno=1,
            msg="Test message",
            args=(),
            exc_info=None,
            func="test_func"
        )
        record.device_id = "device-001"
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        assert log_data["device_id"] == "device-001"
    
    def test_json_formatter_with_execution_time(self):
        """Test that JSON formatter includes execution_time_ms from extra."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.INFO,
            pathname="test.py",
            lineno=1,
            msg="Test message",
            args=(),
            exc_info=None,
            func="test_func"
        )
        record.execution_time_ms = 150
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        assert log_data["execution_time_ms"] == 150
    
    def test_json_formatter_with_command(self):
        """Test that JSON formatter includes command from extra."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.INFO,
            pathname="test.py",
            lineno=1,
            msg="Test message",
            args=(),
            exc_info=None,
            func="test_func"
        )
        record.command = "READ_SENSOR"
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        assert log_data["command"] == "READ_SENSOR"
    
    def test_json_formatter_with_error_code(self):
        """Test that JSON formatter includes error_code from extra."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.ERROR,
            pathname="test.py",
            lineno=1,
            msg="Test error",
            args=(),
            exc_info=None,
            func="test_func"
        )
        record.error_code = "CONNECTION_FAILED"
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        assert log_data["error_code"] == "CONNECTION_FAILED"
    
    def test_json_formatter_with_exception(self):
        """Test that JSON formatter includes exception traceback."""
        formatter = JSONFormatter()
        
        try:
            raise ValueError("Test exception")
        except ValueError:
            import sys
            exc_info = sys.exc_info()
            
            record = logging.LogRecord(
                name="test",
                level=logging.ERROR,
                pathname="test.py",
                lineno=1,
                msg="Test error",
                args=(),
                exc_info=exc_info,
                func="test_func"
            )
            
            result = formatter.format(record)
            log_data = json.loads(result)
            
            assert "exception" in log_data
            assert "ValueError: Test exception" in log_data["exception"]
    
    def test_json_formatter_timestamp_format(self):
        """Test that timestamp is in ISO 8601 format with Z suffix."""
        formatter = JSONFormatter()
        record = logging.LogRecord(
            name="test",
            level=logging.INFO,
            pathname="test.py",
            lineno=1,
            msg="Test message",
            args=(),
            exc_info=None,
            func="test_func"
        )
        
        result = formatter.format(record)
        log_data = json.loads(result)
        
        # Check that timestamp ends with Z (UTC indicator)
        assert log_data["timestamp"].endswith("Z")
        # Check that timestamp contains T separator
        assert "T" in log_data["timestamp"]


class TestSetupLogging:
    """Tests for setup_logging function."""
    
    def test_setup_logging_json_format(self):
        """Test that setup_logging configures JSON formatter."""
        setup_logging(log_level="INFO", log_format="json")
        
        logger = logging.getLogger()
        assert logger.level == logging.INFO
        assert len(logger.handlers) > 0
        
        # Check that handler has JSONFormatter
        handler = logger.handlers[0]
        assert isinstance(handler.formatter, JSONFormatter)
    
    def test_setup_logging_text_format(self):
        """Test that setup_logging configures text formatter."""
        setup_logging(log_level="DEBUG", log_format="text")
        
        logger = logging.getLogger()
        assert logger.level == logging.DEBUG
        assert len(logger.handlers) > 0
        
        # Check that handler has standard formatter
        handler = logger.handlers[0]
        assert not isinstance(handler.formatter, JSONFormatter)
    
    def test_setup_logging_removes_existing_handlers(self):
        """Test that setup_logging removes existing handlers."""
        logger = logging.getLogger()
        initial_handler_count = len(logger.handlers)
        
        setup_logging(log_level="INFO", log_format="json")
        
        # Should have exactly one handler after setup
        assert len(logger.handlers) == 1


class TestGetLogger:
    """Tests for get_logger function."""
    
    def test_get_logger_returns_logger(self):
        """Test that get_logger returns a logger instance."""
        logger = get_logger("test_module")
        
        assert isinstance(logger, logging.Logger)
        assert logger.name == "test_module"
    
    def test_get_logger_different_names(self):
        """Test that get_logger returns different loggers for different names."""
        logger1 = get_logger("module1")
        logger2 = get_logger("module2")
        
        assert logger1.name == "module1"
        assert logger2.name == "module2"
        assert logger1 is not logger2
