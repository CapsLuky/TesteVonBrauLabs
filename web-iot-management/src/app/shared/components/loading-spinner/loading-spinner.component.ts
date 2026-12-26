import { Component, ChangeDetectionStrategy } from '@angular/core';

/**
 * LoadingSpinnerComponent
 *
 * Componente standalone para exibir um indicador de carregamento animado.
 * Utiliza animação Tailwind CSS (animate-spin) para criar um spinner visual.
 *
 * @example
 * ```html
 * <app-loading-spinner />
 * ```
 *
 * Requisitos: 2.2, 2.3, 3.2, 3.3, 10.1, 10.2, 10.4
 */
@Component({
  selector: 'app-loading-spinner',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div role="status" aria-label="Loading" class="flex items-center justify-center p-8">
      <div class="animate-spin rounded-full h-12 w-12 border-b-2 border-primary-600"></div>
    </div>
  `,
  styles: [],
})
export class LoadingSpinnerComponent {}
