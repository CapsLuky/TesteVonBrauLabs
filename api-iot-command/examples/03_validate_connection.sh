#!/bin/sh
set -eu
curl -fsS http://127.0.0.1:8000/device/validate -H 'Content-Type: application/json' -d '{"device_id": "sensor-temp-01"}'
echo
