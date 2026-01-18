"""
Configuration management using Pydantic Settings.

This module handles all application configuration from environment variables,
providing validation and default values.
"""

from pydantic_settings import BaseSettings
from typing import Optional


class Config(BaseSettings):
    """
    Application configuration from environment variables.
    
    All configuration values can be set via environment variables.
    The application will fail to start if required values are missing
    or invalid.
    """
    
    # Service metadata
    service_name: str = "device-agent-api"
    service_version: str = "1.0.0"
    
    # Mock mode configuration
    use_mock: bool = True
    
    # TCP/Telnet settings
    tcp_timeout: int = 30
    
    # Rate limiting configuration
    rate_limit: str = "100/minute"
    
    # Logging configuration
    log_level: str = "INFO"
    log_format: str = "json"
    
    # Server configuration
    host: str = "0.0.0.0"
    port: int = 8000
    
    class Config:
        """Pydantic configuration."""
        env_file = ".env"
        env_file_encoding = "utf-8"
        case_sensitive = False
    
    def validate_config(self) -> None:
        """
        Validates configuration values at startup.
        
        Raises:
            ValueError: If any configuration value is invalid
        """
        # Validate TCP timeout
        if self.tcp_timeout <= 0:
            raise ValueError(f"tcp_timeout must be positive, got {self.tcp_timeout}")
        
        # Validate log level
        valid_log_levels = ["DEBUG", "INFO", "WARNING", "ERROR", "CRITICAL"]
        if self.log_level.upper() not in valid_log_levels:
            raise ValueError(
                f"log_level must be one of {valid_log_levels}, got {self.log_level}"
            )
        
        # Validate port
        if not (1 <= self.port <= 65535):
            raise ValueError(f"port must be between 1 and 65535, got {self.port}")
        
        # Validate rate limit format
        if "/" not in self.rate_limit:
            raise ValueError(
                f"rate_limit must be in format 'N/period', got {self.rate_limit}"
            )


# Global configuration instance
config = Config()
