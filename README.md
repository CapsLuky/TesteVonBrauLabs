**English** · [Português (Brasil)](README.pt-BR.md)

# TerraScope IoT

**Precision agriculture · Device management**

Explore a greenhouse, a soil probe, a weather station and an irrigation valve through an English-language web portal. A fifth sensor is deliberately unavailable so you can inspect the failure path. Every device and reading is simulated.

![TerraScope inventory showing four available devices and one unavailable sensor](docs/portfolio/01-dashboard.png)

## Run locally

Install Docker with Compose v2 or newer, a POSIX shell and OpenSSL. The first build downloads images and packages. From the repository root, run the setup script once. It creates a private, ignored `.env` and refuses to overwrite an existing file.

```sh
./scripts/setup.sh
docker compose config --quiet
docker compose up --build -d --wait
docker compose ps
```

Open [the portal](http://127.0.0.1:4200) and use `DEMO_USER` and `DEMO_PASSWORD` from the root `.env`. Keep `JWT_KEY` private. If the port is occupied, set `PORTAL_PORT=14200` in that file before starting and open [port 14200](http://127.0.0.1:14200). The example file documents the variable names.

Select **Greenhouse A — Temperature Sensor**, choose **Celsius** and press **Run command**. The result shows 24.5 °C, a UTC timestamp, the supplied parameters and elapsed time. Expand **Technical response** to see the payload. Try a 121-minute irrigation timer to see range validation.

| Command settings | Reading |
|---|---|
| ![Temperature command](docs/portfolio/02-device-details.png) | ![Simulated reading](docs/portfolio/03-command-result.png) |

[View the mobile inventory](docs/portfolio/04-mobile.png)

## Architecture

```mermaid
flowchart LR
  Browser -->|loopback| Portal[Angular 22 + Nginx]
  Portal -->|/api · JWT Bearer| API[.NET 10 Minimal APIs]
  API -->|internal HTTP| Agent[Python 3.14 + FastAPI]
  Agent --> Simulator[In-memory simulator]
```

Only Nginx publishes a port. The Angular dev server uses an equivalent proxy to port 5045. TypeScript 6, RxJS 7.8, Tailwind 4, bundled fonts and Lucide icons support the UI. The Core layer validates device commands, the HTTP adapter translates the agent response and Pydantic validates incoming types. See the [API design](docs/sdd/design.md) and [requirements](docs/sdd/requirements.md).

## Offline restart

Keep the built images. The simulator resets on restart.

```sh
docker compose down
docker compose up --no-build --pull never -d --wait
```

## Verification

For source tests, install .NET SDK 10.0.404, uv, curl and Node 24.16.0. Use free local ports 8000 and 9999 for the backend tests. Keep the demo running for Playwright. Install dependencies and Chromium online once.

```sh
(cd api-iot-command && uv venv --python 3.14 .venv314 && uv pip sync --python .venv314 requirements-dev.txt)
(cd web-iot-management && npm ci && npx playwright install chromium)
(cd api-iot-command && USE_MOCK=true .venv314/bin/pytest)
./scripts/test-backend.sh
(cd web-iot-management && npm run build && npm test -- --watch=false && npm run e2e)
```

Use `CAPTURE=1 npm run e2e` in the portal directory to refresh the four images. On native Linux, `./scripts/test-offline.sh` recreates the stack on internal networks, tests via the container bridge address and restores the normal binding. It interrupts local sessions. [Results and audits](docs/validation/final-report.md) · [Human review](docs/sdd/validation.md)

## Security and limits

The demo uses local HTTP and one account. Tokens expire after one hour. Sign-out clears tab storage. Keep secrets and rendered Compose configuration out of logs. Rotate any historical credentials used elsewhere. The catalog is read-only. Write routes remain for compatibility. The valve state is shared in memory. Timer and calibration commands acknowledge settings without scheduling hardware actions. There is no telemetry history. TCP is isolated from the demo and request-supplied destinations are ignored. Stop with `docker compose down`.
