#!/bin/sh
# Requires a prepared api-iot-command/.venv314 and free local ports 8000 and 9999.
set -eu
cd "$(dirname "$0")/.."
dotnet build api-business-rules -c Release
(
    cd api-iot-command
    export USE_MOCK=true
    exec .venv314/bin/uvicorn app.main:app --host 127.0.0.1 --port 8000
) &
agent_pid=$!
trap 'kill "$agent_pid" 2>/dev/null || true' EXIT
for attempt in 1 2 3 4 5 6 7 8 9 10; do
    kill -0 "$agent_pid"
    if curl -fsS http://127.0.0.1:8000/health 2>/dev/null | grep -q '"mock_mode":true'; then
        dotnet test api-business-rules -c Release --no-build
        exit 0
    fi
    sleep 1
done
echo "The local simulation agent did not start." >&2
exit 1
