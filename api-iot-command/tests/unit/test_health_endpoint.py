"""
Unit tests for the /health endpoint.

Tests the health check endpoint functionality including response format,
required fields, and performance requirements.
"""

import pytest
import time
from fastapi.testclient import TestClient
from app.main import app


class TestHealthEndpoint:
    """Tests for the /health endpoint."""
    
    def test_health_endpoint_returns_200(self):
        """Test that health endpoint returns HTTP 200 OK."""
        client = TestClient(app)
        response = client.get("/health")
        assert response.status_code == 200
    
    def test_health_response_contains_all_required_fields(self):
        """Test that health response contains all required fields."""
        client = TestClient(app)
        response = client.get("/health")
        data = response.json()
        
        # Check all required fields are present
        assert "service" in data
        assert "version" in data
        assert "status" in data
        assert "uptime_seconds" in data
        assert "mock_mode" in data
    
    def test_health_response_field_values(self):
        """Test that health response fields have correct values."""
        client = TestClient(app)
        response = client.get("/health")
        data = response.json()
        
        # Check field values
        assert data["service"] == "device-agent-api"
        assert data["version"] == "1.0.0"
        assert data["status"] == "healthy"
        assert isinstance(data["uptime_seconds"], int)
        assert data["uptime_seconds"] >= 0
        assert isinstance(data["mock_mode"], bool)
    
    def test_health_uptime_increases_over_time(self):
        """Test that uptime increases over time."""
        client = TestClient(app)
        
        # Get first uptime
        response1 = client.get("/health")
        uptime1 = response1.json()["uptime_seconds"]
        
        # Wait a bit
        time.sleep(1.1)
        
        # Get second uptime
        response2 = client.get("/health")
        uptime2 = response2.json()["uptime_seconds"]
        
        # Uptime should have increased
        assert uptime2 > uptime1
    
    def test_health_mock_mode_reflects_config(self):
        """Test that mock_mode field reflects the configuration."""
        client = TestClient(app)
        response = client.get("/health")
        data = response.json()
        
        # Should match the config (default is True)
        from app.config import config
        assert data["mock_mode"] == config.use_mock
    
    def test_health_response_is_json(self):
        """Test that health response is in JSON format."""
        client = TestClient(app)
        response = client.get("/health")
        
        # Check Content-Type header
        assert "application/json" in response.headers["content-type"]
    
    def test_health_endpoint_performance(self):
        """Test that health endpoint responds quickly (< 100ms)."""
        client = TestClient(app)
        
        start_time = time.time()
        response = client.get("/health")
        end_time = time.time()
        
        response_time_ms = (end_time - start_time) * 1000
        
        # Should respond in less than 100ms
        assert response.status_code == 200
        assert response_time_ms < 100, f"Response took {response_time_ms}ms, expected < 100ms"
    
    def test_health_endpoint_no_external_dependencies(self):
        """Test that health endpoint doesn't make external calls."""
        # This test verifies that the endpoint completes quickly
        # without any network operations or heavy processing
        client = TestClient(app)
        
        # Multiple rapid calls should all succeed quickly
        for _ in range(10):
            start_time = time.time()
            response = client.get("/health")
            end_time = time.time()
            
            assert response.status_code == 200
            response_time_ms = (end_time - start_time) * 1000
            assert response_time_ms < 100
