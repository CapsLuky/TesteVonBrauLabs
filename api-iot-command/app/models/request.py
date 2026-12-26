"""
Request models for the Device Agent API.

This module defines Pydantic models for validating incoming HTTP requests.
All models include field validators to ensure data integrity.
"""

from pydantic import BaseModel, Field, field_validator, AliasChoices
from typing import List, Optional, Dict


class CommandRequest(BaseModel):
    """
    Request model for device command execution.
    
    Attributes:
        device_id: Unique device identifier (alphanumeric, hyphens, underscores)
        command: Command name (alphanumeric and underscores, converted to uppercase)
        parameters: Dictionary of command parameters (optional)
        host: Legacy field, ignored by the server
        port: Device TCP port (optional if device_id is registered)
    
    Validates: Requirements 4.1, 1.5
    """
    model_config = {"extra": "forbid"}
    device_id: str = Field(
        ..., 
        min_length=1, 
        max_length=100, 
        description="Unique device identifier",
        validation_alias=AliasChoices('device_id', 'deviceId', 'DeviceId')
    )
    command: str = Field(
        ..., 
        min_length=1, 
        max_length=50, 
        description="Command name",
        validation_alias=AliasChoices('command', 'Command')
    )
    parameters: Dict[str, str] = Field(
        default_factory=dict, 
        description="Command parameters as key-value pairs",
        validation_alias=AliasChoices('parameters', 'Parameters')
    )
    host: Optional[str] = Field(
        None, 
        description="Legacy field, ignored by the server"
    )
    port: Optional[int] = Field(
        None, 
        ge=1, 
        le=65535, 
        description="Legacy field, ignored by the server"
    )
    
    @field_validator("device_id")
    @classmethod
    def validate_device_id(cls, v: str) -> str:
        """
        Validate device_id format.
        
        Device IDs must contain only alphanumeric characters, hyphens, and underscores.
        
        Args:
            v: The device_id value to validate
            
        Returns:
            The validated device_id
            
        Raises:
            ValueError: If device_id contains invalid characters
        """
        if not v.replace("-", "").replace("_", "").isalnum():
            raise ValueError(
                "device_id must contain only alphanumeric characters, hyphens, and underscores"
            )
        return v
    
    @field_validator("command")
    @classmethod
    def validate_command(cls, v: str) -> str:
        """
        Validate and normalize command format.
        
        Commands must contain only alphanumeric characters and underscores.
        Commands are automatically converted to uppercase.
        
        Args:
            v: The command value to validate
            
        Returns:
            The validated and uppercased command
            
        Raises:
            ValueError: If command contains invalid characters
        """
        if not v.replace("_", "").isalnum():
            raise ValueError(
                "command must contain only alphanumeric characters and underscores"
            )
        return v.upper()


class ValidationRequest(BaseModel):
    """
    Request model for device connection validation.
    
    Attributes:
        device_id: Unique device identifier
        host: Legacy field, ignored by the server
        port: Device TCP port (optional if device_id is registered)
    
    Validates: Requirements 4.1, 1.5
    """
    model_config = {"extra": "forbid"}
    device_id: str = Field(
        ..., 
        min_length=1, 
        max_length=100,
        description="Unique device identifier"
    )
    host: Optional[str] = Field(
        None, 
        description="Legacy field, ignored by the server"
    )
    port: Optional[int] = Field(
        None, 
        ge=1, 
        le=65535, 
        description="Legacy field, ignored by the server"
    )
    
    @field_validator("device_id")
    @classmethod
    def validate_device_id(cls, v: str) -> str:
        """
        Validate device_id format.
        
        Device IDs must contain only alphanumeric characters, hyphens, and underscores.
        
        Args:
            v: The device_id value to validate
            
        Returns:
            The validated device_id
            
        Raises:
            ValueError: If device_id contains invalid characters
        """
        if not v.replace("-", "").replace("_", "").isalnum():
            raise ValueError(
                "device_id must contain only alphanumeric characters, hyphens, and underscores"
            )
        return v
