from datetime import datetime, timedelta
from fastapi.testclient import TestClient
import pytest
from app.main import app
from app.data.mock_devices import MOCK_DEVICES

client = TestClient(app)
actions = [
    (d.identifier, c) for d in MOCK_DEVICES.values() if d.available for c in d.commands
]


@pytest.mark.parametrize("identifier,action", actions)
def test_every_command(identifier, action):
    params = {
        p.name: p.options[0] if p.options else "10" if p.type == "integer" else "12:30"
        for p in action.command.parameters
    }

    def execute(values):
        return client.post(
            "/device/execute",
            json=dict(deviceId=identifier, command=action.operation, parameters=values),
        )

    data = execute(params).json()["data"]
    assert data["simulated"] and data["value"] is not None
    assert datetime.fromisoformat(data["timestamp"]).utcoffset() == timedelta()
    assert execute(dict(params, unexpected="x")).status_code == 422
    for key in params:
        assert execute({k: v for k, v in params.items() if k != key}).status_code == 422
        for invalid in ["", "invalid", "121", "24:00", 1]:
            assert execute({**params, key: invalid}).status_code == 422


def test_offline_sensor():
    assert (
        client.post(
            "/device/execute",
            json=dict(deviceId="sensor-secondary-01", command="GET_STATUS"),
        ).status_code
        == 503
    )
