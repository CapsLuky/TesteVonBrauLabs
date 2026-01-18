/**
 * Test helper utilities for property-based and unit tests
 */
import { propertyTestConfig } from './test-arbitraries';

/**
 * Export the property test configuration for use in all test files
 */
export { propertyTestConfig };

/**
 * Helper to create a mock sessionStorage for testing
 */
export function createMockSessionStorage(): Storage {
  let store: Record<string, string> = {};

  return {
    getItem: (key: string) => store[key] || null,
    setItem: (key: string, value: string) => {
      store[key] = value;
    },
    removeItem: (key: string) => {
      delete store[key];
    },
    clear: () => {
      store = {};
    },
    key: (index: number) => Object.keys(store)[index] || null,
    length: Object.keys(store).length,
  };
}

/**
 * Helper to create a mock localStorage for testing
 */
export function createMockLocalStorage(): Storage {
  return createMockSessionStorage();
}

/**
 * Helper to wait for async operations in tests
 */
export function waitForAsync(ms: number = 0): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

/**
 * Helper to create a spy object with typed methods
 * Note: This function should only be used in test files where jasmine is available
 */
export function createSpyObj<T>(baseName: string, methodNames: (keyof T)[]): any {
  // This will be properly typed as jasmine.SpyObj<T> in test context
  if (typeof (globalThis as any).jasmine !== 'undefined') {
    return (globalThis as any).jasmine.createSpyObj(baseName, methodNames as string[]);
  }
  throw new Error('createSpyObj can only be used in test environment');
}

/**
 * Helper to format property test names
 * Format: "Feature: <feature-name>, Property <number>: <property-name>"
 */
export function formatPropertyTestName(
  featureName: string,
  propertyNumber: number,
  propertyName: string
): string {
  return `Feature: ${featureName}, Property ${propertyNumber}: ${propertyName}`;
}

/**
 * Helper to extract error messages from ApiResponse
 */
export function extractErrorMessages(errors: Array<{ message: string }>): string[] {
  return errors.map((e) => e.message);
}

/**
 * Helper to check if an element has minimum touch target size (44x44px)
 */
export function hasTouchTargetSize(element: HTMLElement): boolean {
  const rect = element.getBoundingClientRect();
  return rect.width >= 44 && rect.height >= 44;
}

/**
 * Helper to simulate form input
 */
export function setInputValue(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
  input.dispatchEvent(new Event('blur'));
}

/**
 * Helper to trigger click event
 */
export function clickElement(element: HTMLElement): void {
  element.click();
  element.dispatchEvent(new Event('click'));
}
