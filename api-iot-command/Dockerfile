# Python Device Agent API - Dockerfile
# 
# This Dockerfile creates a production-ready container for the Device Agent API.
# It uses Python 3.11 slim as the base image for a smaller footprint while
# maintaining all necessary dependencies.
#
# Validates: Requirements 8.1, 8.3, 8.4

# Use Python 3.11 slim as base image for smaller size
FROM python:3.11-slim

# Set working directory
WORKDIR /app

# Set environment variables
# Prevents Python from writing pyc files to disc
ENV PYTHONDONTWRITEBYTECODE=1
# Prevents Python from buffering stdout and stderr
ENV PYTHONUNBUFFERED=1

# Install system dependencies (if needed for any Python packages)
# The slim image is minimal, so we add only what's necessary
# curl is needed for Docker health checks
RUN apt-get update && \
    apt-get install -y --no-install-recommends \
    gcc \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Copy requirements file first for better Docker layer caching
# This allows Docker to cache the pip install layer if requirements haven't changed
COPY requirements.txt .

# Install Python dependencies
# --no-cache-dir reduces image size by not storing pip cache
RUN pip install --no-cache-dir -r requirements.txt

# Copy application code
# This is done after installing dependencies to leverage Docker layer caching
COPY app/ ./app/
COPY pytest.ini .
COPY .env.example .

# Create a non-root user for security best practices
RUN useradd -m -u 1000 appuser && \
    chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port 8000 for HTTP traffic
EXPOSE 8000

# Health check to verify the service is running
# This allows Docker and orchestration tools to monitor container health
# Using curl for standardized health check across all services
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8000/health || exit 1

# Set CMD to run uvicorn
# Using uvicorn with host 0.0.0.0 to accept connections from outside the container
# Using 1 worker for simplicity; in production, adjust based on CPU cores
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
