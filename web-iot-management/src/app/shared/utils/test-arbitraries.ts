/**
 * Custom arbitraries (generators) for property-based testing with fast-check
 * These generators create random test data for domain models
 */
import * as fc from 'fast-check';
import type { Device, DeviceList } from '../models/device.model';
import type { CommandDescription, Command, Parameter } from '../models/command.model';
import type { ApiResponse, ErrorDetail } from '../models/api-response.model';
import type {
  CommandExecutionRequest,
  CommandExecutionResult,
} from '../models/command-execution.model';
import type { Notification } from '../models/notification.model';

/**
 * Global configuration for all property-based tests
 */
export const propertyTestConfig = {
  numRuns: 100, // Minimum of 100 iterations
  verbose: true, // Detailed logging on failure
  seed: Date.now(), // Random seed for reproducibility
};

/**
 * Generator for Parameter
 */
export const parameterArbitrary: fc.Arbitrary<Parameter> = fc.record({
  name: fc.string({ minLength: 1, maxLength: 30 }),
  description: fc.string({ minLength: 1, maxLength: 100 }),
});

/**
 * Generator for Command
 */
export const commandArbitrary: fc.Arbitrary<Command> = fc.record({
  commandString: fc.string({ minLength: 1, maxLength: 50 }),
  parameters: fc.array(parameterArbitrary, { maxLength: 5 }),
});

/**
 * Generator for CommandDescription
 */
export const commandDescriptionArbitrary: fc.Arbitrary<CommandDescription> = fc.record({
  operation: fc.string({ minLength: 1, maxLength: 50 }),
  description: fc.string({ minLength: 1, maxLength: 200 }),
  command: commandArbitrary,
});

/**
 * Generator for Device
 */
export const deviceArbitrary: fc.Arbitrary<Device> = fc.record({
  identifier: fc.string({ minLength: 1, maxLength: 50 }),
  description: fc.string({ minLength: 1, maxLength: 200 }),
  manufacturer: fc.string({ minLength: 1, maxLength: 100 }),
  url: fc.webUrl(),
  commands: fc.array(commandDescriptionArbitrary, { maxLength: 10 }),
});

/**
 * Generator for DeviceList
 */
export const deviceListArbitrary: fc.Arbitrary<DeviceList> = fc.record({
  identifiers: fc.array(fc.string({ minLength: 1, maxLength: 50 }), {
    minLength: 0,
    maxLength: 20,
  }),
});

/**
 * Generator for ErrorDetail
 */
export const errorDetailArbitrary: fc.Arbitrary<ErrorDetail> = fc.record({
  code: fc.string({ minLength: 1, maxLength: 50 }),
  message: fc.string({ minLength: 1, maxLength: 200 }),
  metadata: fc.option(fc.dictionary(fc.string(), fc.anything()), { nil: null }),
});

/**
 * Generator for ApiResponse<T>
 * Creates both success and failure responses
 */
export function apiResponseArbitrary<T>(
  valueArbitrary: fc.Arbitrary<T>,
): fc.Arbitrary<ApiResponse<T>> {
  return fc.record({
    isSuccess: fc.boolean(),
    value: fc.option(valueArbitrary, { nil: null }),
    errors: fc.array(errorDetailArbitrary, { maxLength: 5 }),
  });
}

/**
 * Generator for successful ApiResponse<T>
 */
export function successApiResponseArbitrary<T>(
  valueArbitrary: fc.Arbitrary<T>,
): fc.Arbitrary<ApiResponse<T>> {
  return fc.record({
    isSuccess: fc.constant(true),
    value: valueArbitrary,
    errors: fc.constant([]),
  });
}

/**
 * Generator for failed ApiResponse<T>
 */
export function failedApiResponseArbitrary<T>(): fc.Arbitrary<ApiResponse<T>> {
  return fc.record({
    isSuccess: fc.constant(false),
    value: fc.constant(null),
    errors: fc.array(errorDetailArbitrary, { minLength: 1, maxLength: 5 }),
  });
}

/**
 * Generator for CommandExecutionRequest
 */
export const commandExecutionRequestArbitrary: fc.Arbitrary<CommandExecutionRequest> = fc.record({
  deviceId: fc.string({ minLength: 1, maxLength: 50 }),
  command: fc.string({ minLength: 1, maxLength: 50 }),
  parameters: fc.dictionary(fc.string({ minLength: 1 }), fc.string()),
});

/**
 * Generator for CommandExecutionResult
 */
export const commandExecutionResultArbitrary: fc.Arbitrary<CommandExecutionResult> = fc.record({
  success: fc.boolean(),
  response: fc.string({ minLength: 0, maxLength: 500 }),
  error: fc.option(fc.string({ minLength: 1, maxLength: 200 }), { nil: null }),
});

/**
 * Generator for Notification
 */
export const notificationArbitrary: fc.Arbitrary<Notification> = fc.record({
  id: fc.uuid(),
  type: fc.constantFrom('success', 'error', 'info'),
  message: fc.string({ minLength: 1, maxLength: 200 }),
  timestamp: fc.integer({ min: 0, max: Date.now() }),
});

/**
 * Generator for valid credentials (admin/sample-pass)
 */
export const validCredentialsArbitrary = fc.record({
  username: fc.constant('admin'),
  password: fc.constant('sample-pass'),
});

/**
 * Generator for invalid credentials (anything except admin/sample-pass)
 */
export const invalidCredentialsArbitrary = fc
  .record({
    username: fc.string(),
    password: fc.string(),
  })
  .filter((creds) => creds.username !== 'admin' || creds.password !== 'sample-pass');

/**
 * Generator for HTTP status codes
 */
export const httpStatusCodeArbitrary = fc.constantFrom(200, 201, 400, 401, 404, 500, 503);

/**
 * Generator for error HTTP status codes
 */
export const errorHttpStatusCodeArbitrary = fc.constantFrom(400, 401, 404, 500, 503);
