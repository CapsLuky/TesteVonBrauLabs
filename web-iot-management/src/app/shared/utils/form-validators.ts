/**
 * Custom form validators for Angular Reactive Forms
 */
import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Validator for non-empty strings (trims whitespace)
 */
export function nonEmptyStringValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (value === null || value === undefined) {
      return { required: true };
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    if (value.trim().length === 0) {
      return { emptyString: true };
    }

    return null;
  };
}

/**
 * Validator for minimum string length (after trimming)
 */
export function minLengthTrimmed(minLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null; // Let required validator handle empty values
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const trimmedLength = value.trim().length;

    if (trimmedLength < minLength) {
      return {
        minLengthTrimmed: {
          requiredLength: minLength,
          actualLength: trimmedLength,
        },
      };
    }

    return null;
  };
}

/**
 * Validator for maximum string length (after trimming)
 */
export function maxLengthTrimmed(maxLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const trimmedLength = value.trim().length;

    if (trimmedLength > maxLength) {
      return {
        maxLengthTrimmed: {
          requiredLength: maxLength,
          actualLength: trimmedLength,
        },
      };
    }

    return null;
  };
}

/**
 * Validator for alphanumeric strings (letters, numbers, spaces, hyphens, underscores)
 */
export function alphanumericValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const alphanumericPattern = /^[a-zA-Z0-9\s\-_]+$/;

    if (!alphanumericPattern.test(value)) {
      return { alphanumeric: true };
    }

    return null;
  };
}

/**
 * Validator for URL format
 */
export function urlValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    try {
      new URL(value);
      return null;
    } catch {
      return { invalidUrl: true };
    }
  };
}

/**
 * Validator for numeric strings
 */
export function numericStringValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const numericPattern = /^-?\d+(\.\d+)?$/;

    if (!numericPattern.test(value.trim())) {
      return { numericString: true };
    }

    return null;
  };
}

/**
 * Validator for integer strings
 */
export function integerStringValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const integerPattern = /^-?\d+$/;

    if (!integerPattern.test(value.trim())) {
      return { integerString: true };
    }

    return null;
  };
}

/**
 * Validator for boolean strings ("true" or "false")
 */
export function booleanStringValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    if (typeof value !== 'string') {
      return { invalidType: true };
    }

    const lowerValue = value.trim().toLowerCase();

    if (lowerValue !== 'true' && lowerValue !== 'false') {
      return { booleanString: true };
    }

    return null;
  };
}

/**
 * Validator for range of numeric values
 */
export function rangeValidator(min: number, max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;

    if (!value) {
      return null;
    }

    const numValue = typeof value === 'string' ? parseFloat(value.trim()) : value;

    if (isNaN(numValue)) {
      return { invalidNumber: true };
    }

    if (numValue < min || numValue > max) {
      return {
        range: {
          min,
          max,
          actual: numValue,
        },
      };
    }

    return null;
  };
}

/**
 * Get user-friendly error message for validation errors
 */
export function getValidationErrorMessage(errors: ValidationErrors): string {
  if (errors['required']) {
    return 'Este campo é obrigatório';
  }

  if (errors['emptyString']) {
    return 'Este campo não pode estar vazio';
  }

  if (errors['minLengthTrimmed']) {
    const { requiredLength } = errors['minLengthTrimmed'];
    return `Mínimo de ${requiredLength} caracteres`;
  }

  if (errors['maxLengthTrimmed']) {
    const { requiredLength } = errors['maxLengthTrimmed'];
    return `Máximo de ${requiredLength} caracteres`;
  }

  if (errors['alphanumeric']) {
    return 'Apenas letras, números, espaços, hífens e underscores são permitidos';
  }

  if (errors['invalidUrl']) {
    return 'URL inválida';
  }

  if (errors['numericString']) {
    return 'Deve ser um número válido';
  }

  if (errors['integerString']) {
    return 'Deve ser um número inteiro';
  }

  if (errors['booleanString']) {
    return 'Deve ser "true" ou "false"';
  }

  if (errors['range']) {
    const { min, max } = errors['range'];
    return `Valor deve estar entre ${min} e ${max}`;
  }

  if (errors['invalidNumber']) {
    return 'Número inválido';
  }

  if (errors['invalidType']) {
    return 'Tipo de dado inválido';
  }

  return 'Valor inválido';
}
