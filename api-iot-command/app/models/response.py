"""
Response models for the Device Agent API.

This module defines Pydantic models for HTTP responses.
All models follow a standardized format for consistency.
"""

from pydantic import BaseModel, Field
from typing import Any, Dict, Optional


class HealthResponse(BaseModel):
    """
    Health check response model.
    
    Attributes:
        service: Service name identifier
        version: Service version string
        status: Health status (default: "healthy")
        uptime_seconds: Time in seconds since service started
        mock_mode: Whether the service is running in mock mode
    
    Validates: Requirements 4.2, 9.2, 9.3
    """
    service: str = Field(..., description="Service name identifier")
    version: str = Field(..., description="Service version string")
    status: str = Field(default="healthy", description="Health status")
    uptime_seconds: int = Field(..., ge=0, description="Time in seconds since service started")
    mock_mode: bool = Field(..., description="Whether the service is running in mock mode")


class ErrorDetail(BaseModel):
    """
    Error detail model for standardized error responses.
    
    Attributes:
        code: Error code identifier (e.g., "CONNECTION_FAILED", "DEVICE_TIMEOUT")
        message: Human-readable error description
    
    Validates: Requirements 4.2, 9.2
    """
    code: str = Field(..., description="Error code identifier")
    message: str = Field(..., description="Human-readable error description")


class CommandResponse(BaseModel):
    """
    Command execution response model.
    
    Attributes:
        success: Whether the command executed successfully
        data: Device response data (present on success)
        error: Error details (present on failure)
        execution_time_ms: Command execution time in milliseconds
    
    Validates: Requirements 4.2, 9.2, 9.3
    """
    success: bool = Field(..., description="Whether the command executed successfully")
    data: Optional[Dict[str, Any]] = Field(
        None, 
        description="Device response data (present on success)"
    )
    error: Optional[ErrorDetail] = Field(
        None, 
        description="Error details (present on failure)"
    )
    execution_time_ms: Optional[int] = Field(
        None, 
        ge=0, 
        description="Command execution time in milliseconds"
    )


class ValidationResponse(BaseModel):
    """
    Connection validation response model.
    
    Attributes:
        device_id: Unique device identifier that was validated
        connected: Whether the device is reachable
        response_time_ms: Connection response time in milliseconds (present on success)
        error: Error message (present on failure)
    
    Validates: Requirements 4.2, 9.2, 9.3
    """
    device_id: str = Field(..., description="Unique device identifier that was validated")
    connected: bool = Field(..., description="Whether the device is reachable")
    response_time_ms: Optional[int] = Field(
        None, 
        ge=0, 
        description="Connection response time in milliseconds (present on success)"
    )
    error: Optional[str] = Field(
        None, 
        description="Error message (present on failure)"
    )
