# TerraScope contributor guide

Keep the browser on one origin. Angular uses relative /api requests, Nginx forwards them to Minimal APIs, and only the .NET adapter calls the internal agent. Keep business validation in Core, transport details in Infrastruture and HTTP mapping in Api. Keep the Python catalog and simulator independent of TCP.

- Use English for user-facing text, local assets and semantic controls. Keep both root guides equivalent. Preserve the original planning tree.
- Retain identifiers, operation codes, the Result envelope and the legacy response string. Extend metadata additively and exercise changes through all three layers.
- Keep credentials in ignored local settings. Never log passwords, keys or tokens. Keep USE_MOCK true in Compose. No device connections, user-controlled destinations or retries of actuator commands.
- Use the SDK in global.json, Node from .nvmrc and Python 3.14. Update lock files with their package managers. Avoid dependency overrides that bypass peer or security checks.
- After the one-time setup in README.md run docker compose config --quiet, docker compose up --build -d --wait and docker compose ps. Run scripts/test-backend.sh, pytest in the agent environment and npm run build, npm test -- --watch=false and npm run e2e in the portal.
- Before delivery check three healthy containers, a single loopback binding, negative auth and validation cases, desktop and mobile flows, and an offline restart. Inspect all four screenshots before replacing evidence. Record versions, audit results and limitations in docs/validation. Human approval requires a human reviewer.
