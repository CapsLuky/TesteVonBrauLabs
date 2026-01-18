"""
Unit tests for configuration management.
"""

import pytest
from app.config import Config


class TestConfig:
    """Tests for Config class."""
    
    def test_config_default_values(self):
        """Test that configuration has correct default values."""
        config = Config()
        
        assert config.service_name == "device-agent-api"
        assert config.service_version == "1.0.0"
        assert config.use_mock is True
        assert config.tcp_timeout == 30
        assert config.rate_limit == "100/minute"
        assert config.log_level == "INFO"
        assert config.log_format == "json"
        assert config.host == "0.0.0.0"
        assert config.port == 8000
    
    def test_config_custom_values(self):
        """Test that configuration accepts custom values."""
        config = Config(
            service_name="test-service",
            use_mock=False,
            tcp_timeout=60,
            log_level="DEBUG"
        )
        
        assert config.service_name == "test-service"
        assert config.use_mock is False
        assert config.tcp_timeout == 60
        assert config.log_level == "DEBUG"
    
    def test_validate_config_valid(self):
        """Test that valid configuration passes validation."""
        config = Config()
        # Should not raise any exception
        config.validate_config()
    
    def test_validate_config_negative_timeout(self):
        """Test that negative TCP timeout fails validation."""
        config = Config(tcp_timeout=-1)
        
        with pytest.raises(ValueError, match="tcp_timeout must be positive"):
            config.validate_config()
    
    def test_validate_config_zero_timeout(self):
        """Test that zero TCP timeout fails validation."""
        config = Config(tcp_timeout=0)
        
        with pytest.raises(ValueError, match="tcp_timeout must be positive"):
            config.validate_config()
    
    def test_validate_config_invalid_log_level(self):
        """Test that invalid log level fails validation."""
        config = Config(log_level="INVALID")
        
        with pytest.raises(ValueError, match="log_level must be one of"):
            config.validate_config()
    
    def test_validate_config_invalid_port_too_low(self):
        """Test that port below 1 fails validation."""
        config = Config(port=0)
        
        with pytest.raises(ValueError, match="port must be between 1 and 65535"):
            config.validate_config()
    
    def test_validate_config_invalid_port_too_high(self):
        """Test that port above 65535 fails validation."""
        config = Config(port=65536)
        
        with pytest.raises(ValueError, match="port must be between 1 and 65535"):
            config.validate_config()
    
    def test_validate_config_invalid_rate_limit_format(self):
        """Test that invalid rate limit format fails validation."""
        config = Config(rate_limit="invalid")
        
        with pytest.raises(ValueError, match="rate_limit must be in format"):
            config.validate_config()
    
    def test_validate_config_valid_log_levels(self):
        """Test that all valid log levels pass validation."""
        valid_levels = ["DEBUG", "INFO", "WARNING", "ERROR", "CRITICAL"]
        
        for level in valid_levels:
            config = Config(log_level=level)
            config.validate_config()  # Should not raise
    
    def test_validate_config_case_insensitive_log_level(self):
        """Test that log level validation is case-insensitive."""
        config = Config(log_level="debug")
        config.validate_config()  # Should not raise
        
        config = Config(log_level="Info")
        config.validate_config()  # Should not raise
