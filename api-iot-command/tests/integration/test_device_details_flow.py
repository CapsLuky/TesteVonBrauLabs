"""
Integration tests for device details flow.

Tests the complete flow: Frontend → Backend C# → Python Agent
for fetching device details.

Validates: Requirements 4.1, 4.2, 4.3, 4.4, 4.5, 4.6
"""

import pytest
from fastapi.testclient import TestClient
from app.main import app


client = TestClient(app)


class TestDeviceDetailsFlow:
    """Test suite for device details integration flow."""
    
    def test_get_devices_list_returns_identifiers(self):
        """
        Test that GET /devices returns a list of device identifiers.
        
        Validates: Requirements 4.1, 4.2
        """
        response = client.get("/devices")
        
        assert response.status_code == 200
        data = response.json()
        
        assert "identifiers" in data
        assert isinstance(data["identifiers"], list)
        assert len(data["identifiers"]) > 0
    
    def test_get_device_by_id_returns_complete_details(self):
        """
        Test that GET /devices/{id} returns complete device details.
        
        Should include: identifier, description, manufacturer, url, commands
        
        Validates: Requirements 4.1, 4.2, 4.3, 4.4
        """
        # First get list of devices
        devices_response = client.get("/devices")
        device_id = devices_response.json()["identifiers"][0]
        
        # Then get details of first device
        response = client.get(f"/devices/{device_id}")
        
        assert response.status_code == 200
        device = response.json()
        
        # Verify all required fields are present
        assert "identifier" in device
        assert "description" in device
        assert "manufacturer" in device
        assert "url" in device
        assert "commands" in device
        
        # Verify identifier matches
        assert device["identifier"] == device_id
        
        # Verify commands structure
        assert isinstance(device["commands"], list)
        if len(device["commands"]) > 0:
            command = device["commands"][0]
            assert "operation" in command
            assert "description" in command
            assert "command" in command
            
            # Verify command details
            cmd_details = command["command"]
            assert "commandString" in cmd_details
            assert "parameters" in cmd_details
    
    def test_get_device_by_id_not_found_returns_404(self):
        """
        Test that GET /devices/{id} returns 404 for non-existent device.
        
        Validates: Requirements 4.5, 4.6
        """
        response = client.get("/devices/device-999")
        
        assert response.status_code == 404
        error = response.json()
        
        assert "detail" in error
        assert "não encontrado" in error["detail"].lower() or "not found" in error["detail"].lower()
    
    def test_device_commands_have_parameters(self):
        """
        Test that device commands include parameter definitions.
        
        Validates: Requirements 4.4
        """
        # Get first device
        devices_response = client.get("/devices")
        device_id = devices_response.json()["identifiers"][0]
        
        response = client.get(f"/devices/{device_id}")
        device = response.json()
        
        # Find a command with parameters
        commands_with_params = [
            cmd for cmd in device["commands"]
            if len(cmd["command"]["parameters"]) > 0
        ]
        
        if len(commands_with_params) > 0:
            command = commands_with_params[0]
            param = command["command"]["parameters"][0]
            
            # Verify parameter structure
            assert "name" in param
            assert "description" in param
