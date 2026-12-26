# Local agent API

GET /health reports mock_mode. GET /devices returns identifiers and summaries. GET /devices/{id} includes commands. POST /device/validate accepts device_id and checks connectivity. The mock transport does not open a socket. POST /device/execute accepts device_id or deviceId, command and a mapping of string parameters. Values are checked against the selected command schema. Legacy host and port fields are ignored.

A successful execution returns success, data, error and execution_time_ms. An unavailable device returns 503 and invalid command parameters return 422. Rate limits return 429 with Retry-After. See the [contract](../../docs/sdd/design.md) and [executable tests](../tests/integration/test_catalog.py).
