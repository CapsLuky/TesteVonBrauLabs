"""
Device models for the Device Agent API.

Defines the data structures for device metadata including
device details, commands, and parameters.
"""

from typing import List
from pydantic import BaseModel, Field


class Parameter(BaseModel):
    """
    Command parameter definition.
    
    Attributes:
        name: Parameter name
        description: Parameter description
    """
    type: str = "select"
    options: list[str] = []
    minimum: int | None = None
    maximum: int | None = None
    required: bool = True
    name: str = Field(..., description="Parameter name")
    description: str = Field(..., description="Parameter description")


class Command(BaseModel):
    """
    Command definition with parameters.
    
    Attributes:
        commandString: The actual command string to send
        parameters: List of parameter definitions
    """
    commandString: str = Field(..., alias="commandString", description="Command string")
    parameters: List[Parameter] = Field(default_factory=list, description="Command parameters")
    


class CommandDescription(BaseModel):
    """
    Command description with metadata.
    
    Attributes:
        operation: Command operation name
        description: Command description
        command: Command details
    """
    operation: str = Field(..., description="Command operation name")
    description: str = Field(..., description="Command description")
    command: Command = Field(..., description="Command details")


class Device(BaseModel):
    """
    Complete device metadata.
    
    Attributes:
        identifier: Unique device identifier
        description: Device description
        manufacturer: Device manufacturer
        url: Device URL or endpoint
        commands: List of available commands
    """
    location: str = ""
    category: str = ""
    available: bool = True
    simulated: bool = True
    identifier: str = Field(..., description="Unique device identifier")
    description: str = Field(..., description="Device description")
    manufacturer: str = Field(..., description="Device manufacturer")
    url: str = Field(..., description="Device URL")
    commands: List[CommandDescription] = Field(default_factory=list, description="Available commands")


class DeviceList(BaseModel):
    """
    List of device identifiers.
    
    Attributes:
        identifiers: List of device identifier strings
    """
    summaries: list[Device] = []
    identifiers: List[str] = Field(default_factory=list, description="Device identifiers")
