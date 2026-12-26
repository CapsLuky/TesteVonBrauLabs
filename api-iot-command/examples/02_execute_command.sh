#!/bin/sh
set -eu
curl -fsS http://127.0.0.1:8000/device/execute -H 'Content-Type: application/json' -d '{"device_id": "sensor-temp-01", "command": "READ_TEMP", "parameters": {"unit": "celsius"}}'
echo
