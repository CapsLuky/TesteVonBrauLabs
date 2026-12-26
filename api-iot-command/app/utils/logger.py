"""
Structured JSON logging configuration.

This module provides structured logging in JSON format for better
observability and log aggregation in production environments.
"""

import logging
import json
import sys
from datetime import UTC, datetime
from typing import Any, Dict, Optional


class JSONFormatter(logging.Formatter):
    """
    Formats log records as structured JSON.
    
    Each log entry includes:
    - timestamp: ISO 8601 formatted UTC timestamp
    - level: Log level (DEBUG, INFO, WARNING, ERROR, CRITICAL)
    - message: Log message
    - module: Module name where log was generated
    - function: Function name where log was generated
    - device_id: Device ID if available (from extra)
    - execution_time_ms: Execution time if available (from extra)
    - exception: Exception traceback if available
    """
    
    def format(self, record: logging.LogRecord) -> str:
        """
        Format a log record as JSON.
        
        Args:
            record: The log record to format
            
        Returns:
            JSON string representation of the log record
        """
        log_data: Dict[str, Any] = {
            "timestamp": datetime.now(UTC).isoformat().replace("+00:00", "Z"),
            "level": record.levelname,
            "message": record.getMessage(),
            "module": record.module,
            "function": record.funcName,
        }
        
        # Add device_id if present in extra
        if hasattr(record, "device_id"):
            log_data["device_id"] = record.device_id
        
        # Add execution_time_ms if present in extra
        if hasattr(record, "execution_time_ms"):
            log_data["execution_time_ms"] = record.execution_time_ms
        
        # Add command if present in extra
        if hasattr(record, "command"):
            log_data["command"] = record.command
        
        # Add error_code if present in extra
        if hasattr(record, "error_code"):
            log_data["error_code"] = record.error_code
        
        # Add path if present in extra
        if hasattr(record, "path"):
            log_data["path"] = record.path
        
        # Add exception information if present
        if record.exc_info:
            log_data["exception"] = self.formatException(record.exc_info)
        
        return json.dumps(log_data)


def setup_logging(log_level: str = "INFO", log_format: str = "json") -> None:
    """
    Configures structured JSON logging for the application.
    
    Args:
        log_level: Logging level (DEBUG, INFO, WARNING, ERROR, CRITICAL)
        log_format: Log format ("json" or "text")
    """
    # Remove any existing handlers
    root_logger = logging.getLogger()
    for handler in root_logger.handlers[:]:
        root_logger.removeHandler(handler)
    
    # Create console handler
    handler = logging.StreamHandler(sys.stdout)
    
    # Set formatter based on format type
    if log_format.lower() == "json":
        handler.setFormatter(JSONFormatter())
    else:
        # Use standard text format for development
        formatter = logging.Formatter(
            "%(asctime)s - %(name)s - %(levelname)s - %(message)s"
        )
        handler.setFormatter(formatter)
    
    # Configure root logger
    root_logger.setLevel(log_level.upper())
    root_logger.addHandler(handler)
    
    # Reduce noise from uvicorn
    logging.getLogger("uvicorn.access").setLevel(logging.WARNING)


def get_logger(name: str) -> logging.Logger:
    """
    Get a logger instance with the specified name.
    
    Args:
        name: Logger name (typically __name__)
        
    Returns:
        Configured logger instance
    """
    return logging.getLogger(name)
