# Portal integration

The [API reference](../../docs/sdd/design.md) is shared by the browser and both services. Angular sends requests to /api on the current origin. AuthInterceptor skips login and external URLs. The device service expects identifiers and optional summaries. Use the operation field as the command identifier and description for display.
