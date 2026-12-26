# Requirements and traceability

The original [planning tree](../../Planejamento%20para%20IA/) remains historical input. The following decisions govern this demo.

| Original specification | Current requirement | Implementation and proof |
|---|---|---|
| Passo 1, API-Donet | Protect inventory, details, writes and execution. Preserve typed result envelopes. | Api/Endpoints, Core/DeviceIot and Integration.Test |
| Passo 2, API-Python | Simulate five agricultural devices and validate every catalog command. Only a server registry can supply transport destinations. | app/data, app/services and tests/integration/test_catalog.py |
| Passo 3, Web | Provide an English, keyboard-accessible dashboard, filters, command forms and timestamped results. | src/app/features, Vitest and e2e/demo.spec.ts |
| Passo 4, integration and JWT | Use real bearer authentication, expiration and logout. Translate agent payloads at the .NET boundary. | AuthService, DemoFactory, ContractTest and Playwright |
| Passo 4, Docker | Start three services with health dependencies. Publish only the portal on loopback and support offline restarts. | docker-compose.yml and scripts/test-offline.sh |

Only deterministic synthetic readings are in scope. Static catalog writes return an error. No real monitoring, persistent history, external cloud, live credentials or device commissioning is required.
