"""
Unit tests for the main FastAPI application.

Tests basic application initialization, configuration, and uptime tracking.
"""

import pytest
from fastapi.testclient import TestClient
from app.main import app, get_uptime_seconds, app_start_time
import time


class TestFastAPIApplication:
    """Tests for FastAPI application initialization."""
    
    def test_app_initialization(self):
        """Test that FastAPI app is properly initialized."""
        assert app is not None
        assert app.title == "Device Agent API"
        assert app.version == "1.0.0"
        assert "IoT Device Communication Proxy" in app.description
    
    def test_cors_middleware_configured(self):
        """Test that CORS middleware is configured."""
        # Check that middleware is configured (FastAPI wraps it)
        # We verify by checking that user_middleware is not empty
        assert len(app.user_middleware) > 0
    
    def test_uptime_calculation(self):
        """Test that uptime is calculated correctly."""
        # Get initial uptime
        uptime1 = get_uptime_seconds()
        assert uptime1 >= 0
        
        # Wait a bit and check uptime increased
        time.sleep(0.1)
        uptime2 = get_uptime_seconds()
        assert uptime2 >= uptime1
    
    def test_app_start_time_is_set(self):
        """Test that app_start_time is set to a valid timestamp."""
        assert app_start_time > 0
        assert app_start_time <= time.time()


class TestApplicationLifespan:
    """Tests for application lifespan management."""
    
    def test_app_can_be_instantiated(self):
        """Test that the app can be instantiated with TestClient."""
        client = TestClient(app)
        assert client is not None
    
    def test_lifespan_context_manager(self):
        """Test that lifespan context manager works."""
        # This test verifies that the app can start and stop cleanly
        with TestClient(app) as client:
            assert client is not None
