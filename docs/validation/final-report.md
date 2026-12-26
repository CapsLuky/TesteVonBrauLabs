# TerraScope validation report

Automated verification on 26 December 2026 used the local Linux workspace and Docker Engine 29.10.2 with Compose 5.8.1. The [baseline](baseline.md) came from the approved assessment.

## Results

| Area | Before | Final run |
|---|---|---|
| Angular | Production built, test types failed | Official CLI migrations through 21.2.28 and 22.3.4. Production builds passed at both stages. Vitest passed 172 cases at 21 and 173 at 22, including a fast-check property with 100 generated lists. |
| .NET | Solution failed with 35 errors | Release build passed with zero warnings and errors. All 166 unit tests passed. |
| Integration | 15 passed, 34 failed | All 53 passed with the local agent, JWT login, OpenAPI, read-only writes and structured Celsius and Fahrenheit checks. |
| Python | 212 passed, 67 failed | All 292 passed, including all command schemas and registry isolation. Two SlowAPI deprecation warnings concern asyncio.iscoroutinefunction. |
| Compose | Required settings missing | Configuration validation, image builds and health checks passed. Three healthy services and one published loopback port. |
| Browser | No end-to-end suite | Five Chromium tests passed, including desktop and mobile reads and all 12 supported commands through the gateway. |
| Offline | Unverified | Recreated the services from local images without pulling or building. All five browser tests passed on isolated networks. |

The portal defaults to 127.0.0.1 port 4200. Another project held that port during verification. The ignored local settings select 14200 and the process using 4200 was left running. Docker lists Nginx image metadata for port 80 without a host mapping. Only the portal port is forwarded.

## Versions checked

| Layer | Versions |
|---|---|
| Browser build | Node 24.16.0, Angular 22.3.4, CLI 22.3.2, TypeScript 6.0.3, RxJS 7.8.2, Tailwind CSS 4.3.5 |
| Browser tests and serving | Vitest 4.1.12, Playwright 1.66.1, Nginx 1.31.2 |
| API | SDK 10.0.404, container ASP.NET Core 10.0.16 |
| Agent | Python 3.14.11, FastAPI 0.168.5, Pydantic 2.14.4, Uvicorn 0.58.0, pytest 9.2.0 |

## Reproduction and evidence

Follow [the root guide](../../README.md) for first-time installation, credentials and test commands. Run docker compose config --quiet, docker compose up --build -d --wait and docker compose ps. The backend helper launches the simulator on loopback for the integration suite. The browser signs in through the real gateway and verifies anonymous denial, incorrect credentials, inventory, filters, unavailable equipment, invalid API parameters, timer bounds, expiration, logout, timestamps, units and simulated provenance.

The Linux offline helper temporarily recreates this Compose project with both networks marked internal, checks Docker network metadata, uses the bridge IP for the browser and restores the portal on exit. Chromium blocks requests to other origins. This isolates the stack without disconnecting the host or other projects. Keep the built images and installed browser locally.

The first visual check caught a stylesheet activation issue under the content security policy. Synchronous same-origin CSS loading resolved it. Playwright now checks the rendered brand size and horizontal overflow before capture. The four final PNGs were visually inspected for layout and sensitive information.

- [Inventory, 1440 × 900](../portfolio/01-dashboard.png)
- [Device and parameters, 1440 × 900](../portfolio/02-device-details.png)
- [Command result, 1440 × 900](../portfolio/03-command-result.png)
- [Mobile inventory, 390 × 844](../portfolio/04-mobile.png)

## Security review

The npm audit, NuGet vulnerable package listing including transitive dependencies, and pip-audit on the fully resolved development file including runtime pins reported no known vulnerabilities in the final graphs. The Python check used the complete pinned list directly. Initial findings included Microsoft.OpenApi, Microsoft.Bcl.Cryptography and System.Security.Cryptography.Xml. Package audit results reflect the available feeds on the verification date and exclude host and base-image OS packages.

The tracked configuration, examples, generated frontend, Compose logs and available Git history were checked for credential patterns. One of two historical commits introduced authentication material into API settings. Active configuration now requires local settings. Historical planning files are preserved as requested. Treat old credentials and signing keys as exposed and rotate them anywhere they were reused. The active demo uses fresh random values. The log comparison found zero matches for the generated password and signing key. No history was rewritten.

This is a local simulation with an in-memory catalog and no external equipment. Validation ran locally without a remote deployment. [Independent human acceptance](../sdd/validation.md) remains pending.
