# System design

Angular stores the bearer token and user in tab-scoped session storage. It checks the expiry on restoration and before attaching credentials to same-origin API calls. The timer and HTTP 401 handler clear the session. Only the server verifies the signature, issuer, audience and lifetime. Logout removes local state. A previously copied JWT remains valid until expiry.

| Route | Access | Purpose |
|---|---|---|
| POST /api/auth/login | Public | JSON username and password yield a token |
| GET /api/device | Bearer | Result with identifiers and optional summaries |
| GET /api/device/{id} | Bearer | Device and commands with parameter metadata |
| POST /api/device/{id}/execute-command | Bearer | Execute one command using a string map |
| POST /api/device, PUT or DELETE /api/device/{id} | Bearer | Retained write routes, HTTP 400 for unsupported demo writes |
| GET /health | Local per service | Process health |
| GET /openapi/v1.json | Development API only | OpenAPI with bearer requirements |

## Execution

The browser submits a device ID, an operation code and named string parameters. The service retrieves the catalog entry before dispatch. Both services reject missing, unexpected and invalid parameters. Python restores catalog order before the transport call. The timer takes a whole duration from 1 to 120 minutes and a 24-hour UTC start time. The secondary sensor returns 503. Unknown devices return 404, invalid commands return 400 and agent timeouts map to 504. Only idempotent catalog requests use the retry policy.

An example request for the greenhouse follows.

```json
{"deviceId":"sensor-temp-01","command":"READ_TEMP","parameters":{"unit":"celsius"}}
```

The internal agent exposes GET /devices, GET /devices/{id}, POST /device/execute and POST /device/validate. Its success body carries data and execution_time_ms. PythonAgentClient keeps the structured data, maps elapsed time to executionTimeMs and serializes data into response for older consumers. The outer envelope retains isSuccess, value and errors. The UI displays data.value, data.unit, data.timestamp and data.simulated. No fabricated historical data is stored.

The demonstration uses a single in-memory valve. Opening or closing changes flow for all sessions until restart. Timers and calibration return acknowledgements. The separate TCP implementation requires explicit non-demo mode and a server-owned registry. Request host and port fields are ignored. The Compose agent has neither a destination registry nor an outbound network route.
