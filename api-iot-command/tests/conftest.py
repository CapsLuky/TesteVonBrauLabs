"""
Pytest configuration and shared fixtures.
"""

import pytest
from app.config import Config


@pytest.fixture
def test_config():
    """
    Provides test configuration with safe defaults.
    
    Returns:
        Config instance configured for testing
    """
    return Config(
        service_name="device-agent-api-test",
        service_version="1.0.0",
        use_mock=True,
        tcp_timeout=5,
        rate_limit="100/minute",
        log_level="DEBUG",
        log_format="text",
        host="127.0.0.1",
        port=8000
    )


@pytest.fixture
def mock_config():
    """
    Provides configuration with mock mode enabled.
    
    Returns:
        Config instance with use_mock=True
    """
    return Config(
        use_mock=True,
        tcp_timeout=5,
        log_level="DEBUG"
    )


@pytest.fixture
def real_config():
    """
    Provides configuration with mock mode disabled.
    
    Returns:
        Config instance with use_mock=False
    """
    return Config(
        use_mock=False,
        tcp_timeout=5,
        log_level="DEBUG"
    )

@pytest.fixture(autouse=True)
def isolate_rate_limits():
    from app.main import limiter
    limiter.reset()
