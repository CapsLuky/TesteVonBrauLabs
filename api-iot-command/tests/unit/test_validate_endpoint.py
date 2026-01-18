"""
Unit tests for the /device/validate endpoint.

Tests the connection validation endpoint functionality including successful
validation, failed validation, timeout handling, and response format.
"""

import pytest
import asyncio
from unittest.mock import AsyncMock, patch
from fastapi.testclient import TestClient
from app.main import app


class TestValidateEndpoint:
    """Tests for the /device/validate endpoint."""
    
    def test_validate_endpoint_with_valid_request(self):
        """Test successful validation with valid request."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        assert response.status_code == 200
        data = response.json()
        
        # Check response structure
        assert "device_id" in data
        assert "connected" in data
        assert data["device_id"] == "device-001"
        assert isinstance(data["connected"], bool)
    
    def test_validate_endpoint_successful_connection(self):
        """Test validation returns connected=true for successful connection."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        data = response.json()
        
        # In mock mode, should always succeed
        assert data["connected"] is True
        assert "response_time_ms" in data
        assert isinstance(data["response_time_ms"], int)
        assert data["response_time_ms"] >= 0
    
    def test_validate_endpoint_without_host_port(self):
        """Test validation with only device_id (uses defaults)."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-002"
        }
        
        response = client.post("/device/validate", json=request_data)
        
        assert response.status_code == 200
        data = response.json()
        assert data["device_id"] == "device-002"
        assert "connected" in data
    
    def test_validate_endpoint_invalid_device_id(self):
        """Test validation with invalid device_id format."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device@invalid!",  # Invalid characters
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        # Should return 422 for validation error
        assert response.status_code == 422
    
    def test_validate_endpoint_invalid_port(self):
        """Test validation with invalid port number."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 99999  # Port out of range
        }
        
        response = client.post("/device/validate", json=request_data)
        
        # Should return 422 for validation error
        assert response.status_code == 422
    
    def test_validate_endpoint_missing_device_id(self):
        """Test validation without required device_id."""
        client = TestClient(app)
        
        request_data = {
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        # Should return 422 for missing required field
        assert response.status_code == 422
    
    @patch('app.services.device_service.DeviceService.validate_connection')
    async def test_validate_endpoint_connection_failure(self, mock_validate):
        """Test validation returns connected=false on connection failure."""
        # Mock the validate_connection to return failure
        mock_validate.return_value = {
            "device_id": "device-001",
            "connected": False,
            "response_time_ms": 100,
            "error": "Connection refused"
        }
        
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        assert response.status_code == 200
        data = response.json()
        assert data["connected"] is False
        assert "error" in data
        assert data["error"] == "Connection refused"
    
    @patch('app.main.get_device_service')
    async def test_validate_endpoint_timeout(self, mock_get_service):
        """Test validation handles timeout gracefully."""
        # Mock the validate_connection to timeout
        async def timeout_side_effect(*args, **kwargs):
            await asyncio.sleep(6)  # Longer than 5 second timeout
            return {"device_id": "device-001", "connected": True}
        
        mock_service = AsyncMock()
        mock_service.validate_connection.side_effect = timeout_side_effect
        mock_get_service.return_value = mock_service
        
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        # Should return 200 with connected=false (not an HTTP error)
        assert response.status_code == 200
        data = response.json()
        assert data["connected"] is False
        assert "error" in data
        assert "timeout" in data["error"].lower()
    
    def test_validate_endpoint_response_format(self):
        """Test that validation response has correct format."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        data = response.json()
        
        # Check required fields
        assert "device_id" in data
        assert "connected" in data
        
        # Check optional fields based on success/failure
        if data["connected"]:
            assert "response_time_ms" in data
        else:
            # May have error field
            pass
    
    def test_validate_endpoint_response_is_json(self):
        """Test that validation response is in JSON format."""
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        response = client.post("/device/validate", json=request_data)
        
        # Check Content-Type header
        assert "application/json" in response.headers["content-type"]
    
    def test_validate_endpoint_completes_within_5_seconds(self):
        """Test that validation completes within 5 seconds."""
        import time
        
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        start_time = time.time()
        response = client.post("/device/validate", json=request_data)
        end_time = time.time()
        
        response_time = end_time - start_time
        
        # Should complete within 5 seconds
        assert response.status_code == 200
        assert response_time < 5.5, f"Validation took {response_time}s, expected < 5.5s"
    
    def test_validate_endpoint_logs_validation_attempts(self, caplog):
        """Test that validation attempts are logged."""
        import logging
        
        client = TestClient(app)
        
        request_data = {
            "device_id": "device-001",
            "host": "192.168.1.100",
            "port": 23
        }
        
        with caplog.at_level(logging.INFO):
            response = client.post("/device/validate", json=request_data)
        
        assert response.status_code == 200
        
        # Check that validation was logged
        log_messages = [record.message for record in caplog.records]
        assert any("validate" in msg.lower() for msg in log_messages)
    
    def test_validate_endpoint_with_different_device_ids(self):
        """Test validation with various device_id formats."""
        client = TestClient(app)
        
        valid_device_ids = [
            "device-001",
            "device_002",
            "DEVICE_123",
            "dev-test-001",
            "sensor_temp_01"
        ]
        
        for device_id in valid_device_ids:
            request_data = {
                "device_id": device_id,
                "host": "192.168.1.100",
                "port": 23
            }
            
            response = client.post("/device/validate", json=request_data)
            
            assert response.status_code == 200
            data = response.json()
            assert data["device_id"] == device_id
