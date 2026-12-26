# Baseline before modernization

The approved assessment recorded these outcomes before implementation.

| Check | Outcome |
|---|---|
| Angular 20 production | Passed |
| Karma and Jasmine | Blocked by stale TypeScript models |
| .NET solution | 35 compilation errors in tests |
| .NET integration project | Built separately, 15 passed and 34 failed |
| Python 3.11 | 212 passed and 67 failed |
| Compose | Missing required agent environment file |

The initial code mixed Basic examples and JWT middleware, compared lists with parameter maps, and read a string response from a structured agent payload. Authentication settings were committed and both backend ports exposed. See the [final report](final-report.md) for the migration results.
