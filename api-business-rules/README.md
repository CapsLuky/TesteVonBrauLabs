# TerraScope API

The [root guide](../README.md) covers Compose and the full test suite. Run [the backend check](../scripts/test-backend.sh) from the root after installing the agent dependencies. It starts the mock locally and stops it on exit.

For local debugging, first start the [agent](../api-iot-command/README.md). Use the generated root settings in a shell at the repository root.

```sh
. ./.env
export Authentication__Username="$DEMO_USER" Authentication__Password="$DEMO_PASSWORD" Jwt__SecretKey="$JWT_KEY"
ASPNETCORE_ENVIRONMENT=Development dotnet run --project api-business-rules/Api --no-launch-profile --urls http://127.0.0.1:5045
```

Inspect /openapi/v1.json in development. The [endpoint reference](Docs/ENDPOINTS.md) explains the public contract. The legacy python-agent folder is an archived prototype. Only api-iot-command runs in the demo.
