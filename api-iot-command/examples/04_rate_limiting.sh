#!/bin/sh
set -eu
for n in $(seq 101); do
    curl -sS -o /dev/null -w '%{http_code}\n' http://127.0.0.1:8000/device/execute -H 'Content-Type: application/json' -d '{"device_id": "sensor-temp-01", "command": "GET_STATUS", "parameters": {}}'
done
echo
