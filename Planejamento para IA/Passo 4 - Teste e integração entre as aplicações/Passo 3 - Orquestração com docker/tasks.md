# Implementation Plan: Docker Orchestration

## Overview

This implementation plan breaks down the Docker orchestration feature into discrete, actionable tasks. The approach follows a logical sequence: first create the Angular Dockerfile, then the root docker-compose.yml, configure environment variables, add health checks, clean up old configurations, and finally document the setup. Each task builds on previous work to ensure incremental progress and early validation.

## Tasks

- [x] 1. Create Angular Application Dockerfile
  - Create `web-iot-management/Dockerfile` with multi-stage build
  - Build stage: Use `node:20-alpine`, install dependencies, run `ng build`
  - Runtime stage: Use `nginx:alpine`, copy built files from build stage
  - Configure Nginx to listen on port 4200
  - Add Angular routing support with `try_files` directive
  - Include health check endpoint at `/health`
  - Run as non-root user for security
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 1.6_

- [x] 2. Create Nginx Configuration for Angular App
  - Create `web-iot-management/nginx.conf` with server configuration
  - Configure server to listen on port 4200
  - Set document root to `/usr/share/nginx/html`
  - Add location block for Angular routing (try_files $uri $uri/ /index.html)
  - Add `/health` endpoint that returns 200 OK
  - Add security headers (X-Frame-Options, X-Content-Type-Options, X-XSS-Protection)
  - _Requirements: 1.4, 1.5, 1.6_

- [ ] 3. Create Root Docker Compose Configuration
  - [x] 3.1 Create `docker-compose.yml` at workspace root with three service definitions
    - Define `python-api` service with build context `./api-iot-command`
    - Define `dotnet-api` service with build context `./api-business-rules` and dockerfile `./api-business-rules/Api/Dockerfile`
    - Define `angular-app` service with build context `./web-iot-management`
    - _Requirements: 2.1, 2.2, 2.3_

  - [x] 3.2 Configure port mappings for all services
    - Map python-api: `8000:8000`
    - Map dotnet-api: `5045:8080`
    - Map angular-app: `4200:4200`
    - _Requirements: 3.1, 3.2, 3.3_

  - [x] 3.3 Configure custom bridge network
    - Create network named `iot-network` with bridge driver
    - Connect all three services to the network
    - _Requirements: 4.1, 4.2_

  - [x] 3.4 Configure service dependencies
    - Set `dotnet-api` to depend on `python-api`
    - Set `angular-app` to depend on both `dotnet-api` and `python-api`
    - _Requirements: 2.7_

- [ ] 4. Configure Environment Variables
  - [x] 4.1 Configure Python API environment
    - Add `env_file` reference to `./api-iot-command/.env`
    - Preserve all existing environment variable configuration
    - _Requirements: 5.1, 7.3_

  - [x] 4.2 Configure .NET API environment
    - Add `ASPNETCORE_ENVIRONMENT=Development`
    - Add `ASPNETCORE_URLS=http://+:8080`
    - Add `PythonApiUrl=http://python-api:8000` for inter-service communication
    - _Requirements: 5.2, 5.5_

  - [x] 4.3 Update Angular environment files for browser-side API calls
    - Update `web-iot-management/src/environments/environment.ts` to use `http://localhost:5045/api`
    - Update `web-iot-management/src/environments/environment.prod.ts` to use `http://localhost:5045/api`
    - Add deviceApiUrl configuration pointing to `http://localhost:8000`
    - _Requirements: 5.3, 5.4_

- [ ] 5. Configure Health Checks
  - [x] 5.1 Add health check for Python API
    - Configure healthcheck with test command: `curl -f http://localhost:8000/health`
    - Set interval: 30s, timeout: 10s, start_period: 40s, retries: 3
    - _Requirements: 6.1, 6.5_

  - [x] 5.2 Add health check for .NET API
    - Configure healthcheck with test command: `curl -f http://localhost:8080/health`
    - Set interval: 30s, timeout: 10s, start_period: 40s, retries: 3
    - Note: Requires /health endpoint to be added to .NET API (separate task)
    - _Requirements: 6.2, 6.5_

  - [x] 5.3 Add health check for Angular App
    - Configure healthcheck with test command: `curl -f http://localhost:4200/health`
    - Set interval: 30s, timeout: 10s, start_period: 40s, retries: 3
    - _Requirements: 6.3, 6.5_

- [x] 6. Add Health Endpoint to .NET API
  - Create minimal health check endpoint at `/health` in api-business-rules
  - Return 200 OK with simple JSON response: `{"status": "healthy"}`
  - Add endpoint to `api-business-rules/Api/Endpoints/HealthEndpoints.cs` (or similar)
  - Register endpoint in Program.cs
  - _Requirements: 6.2_

- [ ] 7. Configure Resource Limits
  - [x] 7.1 Add resource limits for Python API
    - Set CPU limit: 1.0, memory limit: 512M
    - Set CPU reservation: 0.5, memory reservation: 256M
    - Add restart policy: `unless-stopped`
    - _Requirements: 10.1, 10.2, 10.4_

  - [x] 7.2 Add resource limits for .NET API
    - Set CPU limit: 1.0, memory limit: 512M
    - Set CPU reservation: 0.5, memory reservation: 256M
    - Add restart policy: `unless-stopped`
    - _Requirements: 10.1, 10.2, 10.4_

  - [x] 7.3 Add resource limits for Angular App
    - Set CPU limit: 0.5, memory limit: 256M
    - Set CPU reservation: 0.25, memory reservation: 128M
    - Add restart policy: `unless-stopped`
    - _Requirements: 10.1, 10.2, 10.4_

- [x] 8. Add Container Names and Logging Configuration
  - Add container names: `iot-python-api`, `iot-dotnet-api`, `iot-angular-app`
  - Configure JSON file logging with max-size: 10m, max-file: 3
  - _Requirements: 2.1_

- [x] 9. Remove Old Docker Compose Configuration
  - Delete `api-iot-command/docker-compose.yml`
  - Verify all functionality is preserved in root docker-compose.yml
  - _Requirements: 7.1, 7.2_

- [ ] 10. Create Documentation
  - [x] 10.1 Create or update workspace root README.md with Docker orchestration section
    - Add "Docker Orchestration" section to README
    - Document prerequisites (Docker, Docker Compose, .env file)
    - Document quick start commands (up, down, logs, ps)
    - Document service URLs and port mappings
    - Document development commands (build, restart, logs for specific services)
    - Document troubleshooting steps
    - _Requirements: 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 8.8_

  - [ ]* 10.2 Create integration test script
    - Create `test-docker-orchestration.sh` script
    - Test service startup with `docker-compose up -d`
    - Test health checks with `docker-compose ps`
    - Test HTTP endpoints with curl
    - Test inter-service communication
    - Clean up with `docker-compose down`
    - _Requirements: 6.4_

- [x] 11. Checkpoint - Verify Docker Orchestration
  - Run `docker-compose config` to validate YAML syntax
  - Run `docker-compose up -d` to start all services
  - Verify all services start successfully with `docker-compose ps`
  - Check health status shows all services healthy
  - Test Angular app at http://localhost:4200
  - Test .NET API at http://localhost:5045/health
  - Test Python API at http://localhost:8000/health
  - Verify inter-service communication works
  - Run `docker-compose down` to clean up
  - Ensure all tests pass, ask the user if questions arise

- [ ]* 12. Write Configuration Validation Tests
  - [ ]* 12.1 Write tests for Docker Compose configuration structure
    - **Property 2: Docker Compose Service Definitions**
    - **Validates: Requirements 2.1, 2.2, 2.3**
    - Test that docker-compose.yml defines three services with correct names
    - Test that each service has correct build context
    - Test that services are connected to iot-network

  - [ ]* 12.2 Write tests for port mapping configuration
    - **Property 3: Port Mapping Configuration**
    - **Validates: Requirements 3.1, 3.2, 3.3, 3.4**
    - Test that port mappings match specification
    - Test that no duplicate host ports exist

  - [ ]* 12.3 Write tests for environment variable configuration
    - **Property 5: Environment Variable Configuration**
    - **Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.5**
    - Test that Python API has env_file reference
    - Test that .NET API has required environment variables
    - Test that service URLs are correctly configured

  - [ ]* 12.4 Write tests for health check configuration
    - **Property 6: Health Check Configuration**
    - **Validates: Requirements 6.1, 6.2, 6.3, 6.5**
    - Test that all services have healthcheck configured
    - Test that healthcheck has required fields (interval, timeout, retries)

  - [ ]* 12.5 Write tests for resource limits configuration
    - **Property 7: Resource Limits Configuration**
    - **Validates: Requirements 10.1, 10.2, 10.4**
    - Test that all services have resource limits and reservations
    - Test that restart policies are configured

- [ ]* 13. Write Dockerfile Validation Tests
  - [ ]* 13.1 Write tests for Angular Dockerfile structure
    - **Property 1: Angular Dockerfile Multi-Stage Structure**
    - **Validates: Requirements 1.1, 1.2**
    - Test that Dockerfile contains two stages (build and runtime)
    - Test that build stage uses Node.js base image
    - Test that runtime stage uses Nginx base image
    - Test that runtime stage copies from build stage

  - [ ]* 13.2 Write tests for Nginx configuration
    - Test that nginx.conf has Angular routing support (try_files)
    - Test that nginx.conf has /health endpoint
    - Test that nginx.conf listens on port 4200

- [ ]* 14. Write Documentation Validation Tests
  - **Property 8: Documentation Completeness**
  - **Validates: Requirements 8.1, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 8.8**
  - Test that README contains "docker-compose up" command
  - Test that README contains "docker-compose down" command
  - Test that README contains port mappings
  - Test that README contains prerequisites section
  - Test that README contains troubleshooting section

## Notes

- Tasks marked with `*` are optional and can be skipped for faster MVP
- Each task references specific requirements for traceability
- Checkpoint at task 11 ensures all services work together before proceeding to tests
- Configuration validation tests verify YAML structure and values
- Integration test script provides automated verification of the orchestration
- The .NET API health endpoint (task 6) is a prerequisite for the .NET health check (task 5.2)
