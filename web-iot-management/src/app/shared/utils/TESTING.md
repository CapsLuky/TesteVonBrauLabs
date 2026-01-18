# Property-Based Testing Guide

This project uses **fast-check** for property-based testing alongside traditional unit tests with Jasmine.

## What is Property-Based Testing?

Property-based testing validates that certain properties (invariants) hold true for all possible inputs, rather than testing specific examples. The testing library generates hundreds of random inputs to verify these properties.

## Configuration

All property-based tests use the configuration defined in `test-arbitraries.ts`:

```typescript
export const propertyTestConfig = {
  numRuns: 100,      // Run each property test 100 times
  verbose: true,     // Show detailed output on failure
  seed: Date.now(),  // Random seed for reproducibility
};
```

## Custom Arbitraries (Generators)

The `test-arbitraries.ts` file provides generators for all domain models:

- `deviceArbitrary` - Generates random Device objects
- `commandDescriptionArbitrary` - Generates random CommandDescription objects
- `apiResponseArbitrary<T>` - Generates random ApiResponse<T> objects
- `validCredentialsArbitrary` - Generates valid credentials (admin/admin123)
- `invalidCredentialsArbitrary` - Generates invalid credentials
- And many more...

## Writing Property-Based Tests

### Basic Structure

```typescript
import * as fc from 'fast-check';
import { propertyTestConfig, deviceArbitrary } from '@shared/utils/test-arbitraries';
import { formatPropertyTestName } from '@shared/utils/test-helpers';

describe('DeviceService', () => {
  it(formatPropertyTestName('iot-device-management-frontend', 6, 'Exibição Completa de Dispositivos'), () => {
    fc.assert(
      fc.property(
        deviceArbitrary,
        (device) => {
          // Test that all device fields are displayed
          expect(device.identifier).toBeDefined();
          expect(device.description).toBeDefined();
          // ... more assertions
        }
      ),
      propertyTestConfig
    );
  });
});
```

### Using Multiple Generators

```typescript
it('should handle any device and command combination', () => {
  fc.assert(
    fc.property(
      deviceArbitrary,
      commandDescriptionArbitrary,
      (device, command) => {
        // Test logic here
      }
    ),
    propertyTestConfig
  );
});
```

### Testing Success and Failure Cases

```typescript
import { successApiResponseArbitrary, failedApiResponseArbitrary } from '@shared/utils/test-arbitraries';

it('should handle both success and failure responses', () => {
  fc.assert(
    fc.property(
      fc.oneof(
        successApiResponseArbitrary(deviceArbitrary),
        failedApiResponseArbitrary()
      ),
      (response) => {
        if (response.isSuccess) {
          expect(response.value).toBeDefined();
          expect(response.errors).toEqual([]);
        } else {
          expect(response.value).toBeNull();
          expect(response.errors.length).toBeGreaterThan(0);
        }
      }
    ),
    propertyTestConfig
  );
});
```

## Test Naming Convention

All property-based tests should use the naming format:

```
Feature: <feature-name>, Property <number>: <property-name>
```

Use the `formatPropertyTestName()` helper:

```typescript
formatPropertyTestName('iot-device-management-frontend', 1, 'Autenticação com Credenciais Válidas')
```

## Running Tests

```bash
# Run all tests
npm test

# Run tests in watch mode
npm test -- --watch

# Run tests with coverage
npm test -- --code-coverage
```

## Debugging Failed Properties

When a property test fails, fast-check will:

1. Show the failing input that caused the failure
2. Attempt to "shrink" the input to find the minimal failing case
3. Display the seed used (for reproducibility)

To reproduce a failure:

```typescript
fc.assert(
  fc.property(/* ... */),
  { ...propertyTestConfig, seed: 1234567890 } // Use the seed from the failure
);
```

## Best Practices

1. **Keep properties simple** - Test one invariant per property
2. **Use appropriate generators** - Choose generators that match your domain
3. **Combine with unit tests** - Use unit tests for specific examples, properties for general behavior
4. **Test edge cases explicitly** - While properties cover many cases, explicit edge case tests are still valuable
5. **Document properties** - Clearly state what invariant each property validates

## Resources

- [fast-check documentation](https://github.com/dubzzz/fast-check)
- [Property-Based Testing Guide](https://github.com/dubzzz/fast-check/blob/main/documentation/Guides.md)
- [Built-in Arbitraries](https://github.com/dubzzz/fast-check/blob/main/documentation/Arbitraries.md)
