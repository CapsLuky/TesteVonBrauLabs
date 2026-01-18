# Common Errors and Solutions

**Last Updated:** January 18, 2026  
**Purpose:** Document common errors encountered during development and their solutions

---

## Table of Contents

1. [Uvicorn Import Errors](#uvicorn-import-errors)
2. [Dependency Injection Issues](#dependency-injection-issues)
3. [Environment Configuration](#environment-configuration)
4. [Testing Issues](#testing-issues)

---

## Uvicorn Import Errors

### Error 1: "Could not import module 'main'"

**Error Message:**
```
ERROR: Error loading ASGI app. Could not import module "main".
```

**Cause:**
Using incorrect module path when starting uvicorn. The application is in `app/main.py`, not `main.py` at the root.

**Incorrect Command:**
```bash
uvicorn main:app --reload
```

**Correct Command:**
```bash
uvicorn app.main:app --reload
```

**Explanation:**
- The format is: `uvicorn <module_path>:<app_variable> --reload`
- Module path: `app.main` (Python import path to the file)
- App variable: `app` (name of the FastAPI instance in the file)

**Project Structure:**
```
api-iot-command/
├── app/              ← Module is here
│   ├── main.py      ← File with FastAPI app
│   ├── config.py
│   ├── models/
│   ├── services/
│   └── utils/
├── tests/
└── requirements.txt
```

**Alternative Commands:**

Using Python module syntax:
```bash
python -m uvicorn app.main:app --reload
```

With specific host and port:
```bash
uvicorn app.main:app --reload --host 127.0.0.1 --port 8000
```

With log level:
```bash
uvicorn app.main:app --reload --log-level info
```

**Prevention:**
- Always use `app.main:app` for this project
- Check project structure before running uvicorn
- Use the commands documented in README.md

---

## Dependency Injection Issues

### Error 2: "DeviceService not initialized"

**Symptoms:**
- Endpoints fail with service-related errors
- Tests fail with dependency injection errors

**Cause:**
After refactoring to use dependency injection, old code may still reference a global `device_service` variable.

**Solution:**
Ensure all endpoints use the dependency injection pattern:

**Incorrect (Old Pattern):**
```python
# Global variable (anti-pattern)
device_service = DeviceService(...)

@app.post("/device/execute")
async def execute_command(body: CommandRequest):
    result = await device_service.execute_command(...)
```

**Correct (Dependency Injection):**
```python
# Dependency function
def get_device_service() -> DeviceService:
    return DeviceService(
        use_mock=config.use_mock,
        tcp_timeout=config.tcp_timeout
    )

# Endpoint with dependency
@app.post("/device/execute")
async def execute_command(
    request: Request,
    body: CommandRequest,
    device_service: Annotated[DeviceService, Depends(get_device_service)]
):
    result = await device_service.execute_command(...)
```

**Validation:**
Check server logs for: `"DeviceService initialized in MOCK mode"` on each request.

---

## Environment Configuration

### Error 3: "Configuration validation failed"

**Error Message:**
```
Configuration validation failed: [specific error]
```

**Cause:**
Missing or invalid environment variables.

**Solution:**

1. **Create .env file:**
```bash
cp .env.example .env
```

2. **Check required variables:**
```env
# Service Configuration
SERVICE_NAME=device-agent-api
SERVICE_VERSION=1.0.0

# Operation Mode
USE_MOCK=true

# TCP Configuration
TCP_TIMEOUT=30

# Logging
LOG_LEVEL=INFO
LOG_FORMAT=json
```

3. **Validate configuration:**
```python
from app.config import config
config.validate_config()
```

**Common Issues:**
- `USE_MOCK` must be "true" or "false" (string, not boolean)
- `TCP_TIMEOUT` must be a positive integer
- `LOG_LEVEL` must be one of: DEBUG, INFO, WARNING, ERROR, CRITICAL
- `LOG_FORMAT` must be "json" or "text"

---

## Testing Issues

### Error 4: "Rate limiting test failures"

**Symptoms:**
Tests fail with rate limit exceeded errors, especially when running multiple test files.

**Cause:**
Rate limiter accumulates requests across test runs without reset.

**Solution:**

**Option 1: Run tests in isolation**
```bash
pytest tests/unit/test_health_endpoint.py -v
pytest tests/unit/test_execute_endpoint.py -v
```

**Option 2: Use test fixtures to reset rate limiter**
```python
@pytest.fixture(autouse=True)
def reset_rate_limiter():
    # Reset rate limiter before each test
    from app.main import limiter
    limiter.reset()
    yield
```

**Option 3: Increase rate limits for testing**
```python
# In test configuration
@app.post("/device/execute")
@limiter.limit("1000/minute")  # Higher limit for tests
async def execute_command(...):
    ...
```

### Error 5: "Import errors in tests"

**Error Message:**
```
ModuleNotFoundError: No module named 'app'
```

**Cause:**
Tests not running from project root or PYTHONPATH not set.

**Solution:**

1. **Always run from project root:**
```bash
cd /path/to/api-iot-command
pytest tests/
```

2. **Check pytest.ini:**
```ini
[pytest]
pythonpath = .
testpaths = tests
```

3. **Verify project structure:**
```
api-iot-command/
├── app/
├── tests/
├── pytest.ini
└── requirements.txt
```

### Error 6: "Async test failures"

**Error Message:**
```
RuntimeError: Event loop is closed
```

**Cause:**
Async tests not properly configured with pytest-asyncio.

**Solution:**

1. **Install pytest-asyncio:**
```bash
pip install pytest-asyncio
```

2. **Configure in pytest.ini:**
```ini
[pytest]
asyncio_mode = auto
```

3. **Mark async tests:**
```python
import pytest

@pytest.mark.asyncio
async def test_async_function():
    result = await some_async_function()
    assert result is not None
```

---

## Docker Issues

### Error 7: "Docker build fails"

**Common Causes:**

1. **Missing .dockerignore:**
```
# .dockerignore
.venv/
__pycache__/
*.pyc
.pytest_cache/
.mypy_cache/
.coverage
htmlcov/
```

2. **Wrong Python version:**
Check Dockerfile uses Python 3.12:
```dockerfile
FROM python:3.12-slim
```

3. **Dependencies not installed:**
```bash
docker build --no-cache -t device-agent-api .
```

### Error 8: "Container exits immediately"

**Cause:**
Application crashes on startup.

**Solution:**

1. **Check logs:**
```bash
docker logs <container_id>
```

2. **Run interactively:**
```bash
docker run -it --rm device-agent-api /bin/bash
```

3. **Verify environment variables:**
```bash
docker run --env-file .env device-agent-api
```

---

## Type Checking Issues

### Error 9: "Mypy type errors after refactoring"

**Symptoms:**
Type checking fails after code changes.

**Solution:**

1. **Clear mypy cache:**
```bash
rm -rf .mypy_cache/
mypy app/
```

2. **Check type hints:**
```python
# Correct
from typing import Annotated
device_service: Annotated[DeviceService, Depends(get_device_service)]

# Incorrect
device_service: DeviceService = Depends(get_device_service)
```

3. **Verify imports:**
```python
from typing import Annotated  # Python 3.12
from fastapi import Depends
```

---

## Performance Issues

### Error 10: "Slow response times"

**Symptoms:**
Endpoints taking longer than expected to respond.

**Diagnosis:**

1. **Check mock mode:**
```python
# Mock mode has intentional delays (100-500ms)
USE_MOCK=true
```

2. **Check TCP timeout:**
```python
# Default is 30 seconds
TCP_TIMEOUT=30
```

3. **Monitor logs:**
```bash
# Check execution_time_ms in logs
grep "execution_time_ms" logs.json
```

**Solutions:**

1. **For development, use mock mode:**
```env
USE_MOCK=true
```

2. **Adjust TCP timeout if needed:**
```env
TCP_TIMEOUT=10  # Reduce for faster failures
```

3. **Enable connection pooling (future enhancement)**

---

## Logging Issues

### Error 11: "Logs not in JSON format"

**Cause:**
LOG_FORMAT not set to "json".

**Solution:**
```env
LOG_FORMAT=json
```

**Verify:**
```bash
# Logs should look like:
{"timestamp": "2026-01-18T...", "level": "INFO", "message": "..."}

# Not like:
2026-01-18 INFO: ...
```

---

## Quick Reference

### Most Common Errors

| Error | Quick Fix |
|-------|-----------|
| "Could not import module 'main'" | Use `uvicorn app.main:app` |
| Rate limit exceeded in tests | Run tests in isolation |
| Configuration validation failed | Check .env file |
| Import errors in tests | Run from project root |
| Async test failures | Install pytest-asyncio |
| Docker build fails | Check .dockerignore |
| Type errors after refactoring | Clear mypy cache |
| Slow responses | Check USE_MOCK setting |

### Useful Commands

```bash
# Start server correctly
uvicorn app.main:app --reload

# Run tests
pytest tests/ -v

# Check types
mypy app/

# Check coverage
pytest --cov=app tests/

# Build Docker
docker build -t device-agent-api .

# Run Docker
docker run -p 8000:8000 --env-file .env device-agent-api
```

---

## Getting Help

If you encounter an error not listed here:

1. **Check logs:**
   - Server logs: Look for ERROR level messages
   - Test logs: Run with `-v` flag for verbose output

2. **Verify configuration:**
   - Check .env file
   - Validate with `config.validate_config()`

3. **Check documentation:**
   - [README.md](../README.md)
   - [API Documentation](PYTHON_AGENT_API.md)
   - [Session Reports](INDEX.md)

4. **Review recent changes:**
   - Check git diff
   - Review refactoring reports

---

**Document Updated:** January 18, 2026  
**Status:** Active  
**Maintainer:** Development Team
