# Frontend tests

Run npm test -- --watch=false from web-iot-management. Vitest supplies vi.fn and vi.spyOn. Angular TestBed uses HTTP testing providers for login and the interceptor. The inventory property test uses fast-check and the generators in test-arbitraries.ts. Its fixture values have no access to the running portal. Real sign-in is exercised only by Playwright using ignored local settings.
