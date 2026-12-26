# TerraScope portal

Use [Compose](../README.md) for the demo. For local development use Node from .nvmrc, run npm ci and npm start, and start the [API](../api-business-rules/README.md) on loopback port 5045. Stop the Compose portal first if it uses the same port as ng serve. The dev server proxies /api/** to the API.

Run npm test -- --watch=false for Vitest, npm run build for production and npm run e2e against Compose for Chromium. Playwright uses the root .env and matches PORTAL_PORT. The CAPTURE=1 option writes evidence to docs/portfolio.
