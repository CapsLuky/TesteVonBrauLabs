# TerraScope simulation agent

Use [Compose](../README.md) for the full demo. Compose does not publish this service. For standalone development, prepare .venv314 following the root instructions and run the following from this directory.

```sh
USE_MOCK=true .venv314/bin/uvicorn app.main:app --host 127.0.0.1 --port 8000
```

See the [agent schema](docs/PYTHON_AGENT_API.md) and [examples](examples/README.md). The active schema lives in app/data/mock_devices.py. For changes to the dependencies, edit requirements.in and requirements-dev.in and regenerate the pinned files with uv pip compile using Python 3.14. Constrain the development lock with -c requirements.txt.

The TCP adapter is isolated. It requires an explicit non-demo setting and a server-owned destinations map keyed by catalog identifier. No registry entries are supplied. Never use a physical endpoint in automated tests. Older session reports in docs describe the original prototype.
