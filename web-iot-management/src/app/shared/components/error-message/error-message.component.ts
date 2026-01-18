import { Component, ChangeDetectionStrategy, input, output } from '@angular/core';

/**
 * ErrorMessageComponent
 *
 * Componente standalone para exibir mensagens de erro com opção de retry.
 * Utiliza input() e output() functions seguindo as melhores práticas do Angular 20.
 *
 * @example
 * ```html
 * <app-error-message
 *   [message]="errorMessage()"
 *   (retry)="onRetry()" />
 * ```
 *
 * Requisitos: 2.2, 2.3, 3.2, 3.3, 10.1, 10.2, 10.4
 */
@Component({
  selector: 'app-error-message',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card max-w-md mx-auto text-center">
      <div class="mb-4">
        <svg
          class="mx-auto h-12 w-12 text-error-600"
          fill="none"
          viewBox="0 0 24 24"
          stroke="currentColor"
          aria-hidden="true">
          <path
            stroke-linecap="round"
            stroke-linejoin="round"
            stroke-width="2"
            d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
        </svg>
      </div>

      <h3 class="text-lg font-semibold text-secondary-900 mb-2">
        Erro ao carregar
      </h3>

      <p class="text-error-600 mb-6">
        {{ message() }}
      </p>

      <button
        type="button"
        class="btn-primary"
        (click)="retry.emit()">
        Tentar Novamente
      </button>
    </div>
  `,
  styles: []
})
export class ErrorMessageComponent {
  /**
   * Mensagem de erro a ser exibida
   */
  message = input.required<string>();

  /**
   * Evento emitido quando o usuário clica no botão de retry
   */
  retry = output<void>();
}
