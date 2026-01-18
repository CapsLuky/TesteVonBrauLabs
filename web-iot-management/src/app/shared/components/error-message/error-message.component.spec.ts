import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ErrorMessageComponent } from './error-message.component';

describe('ErrorMessageComponent', () => {
  let component: ErrorMessageComponent;
  let fixture: ComponentFixture<ErrorMessageComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ErrorMessageComponent],
      providers: [provideZonelessChangeDetection()]
    }).compileComponents();

    fixture = TestBed.createComponent(ErrorMessageComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display error message', () => {
    const errorMessage = 'Erro ao carregar dispositivos';
    fixture.componentRef.setInput('message', errorMessage);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const messageElement = compiled.querySelector('p.text-error-600');

    expect(messageElement).toBeTruthy();
    expect(messageElement?.textContent?.trim()).toBe(errorMessage);
  });

  it('should render error icon', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const icon = compiled.querySelector('svg');

    expect(icon).toBeTruthy();
    expect(icon?.classList.contains('text-error-600')).toBe(true);
  });

  it('should render retry button with correct classes', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const button = compiled.querySelector('button');

    expect(button).toBeTruthy();
    expect(button?.classList.contains('btn-primary')).toBe(true);
    expect(button?.textContent?.trim()).toBe('Tentar Novamente');
  });

  it('should emit retry event when button is clicked', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    let retryEmitted = false;
    component.retry.subscribe(() => {
      retryEmitted = true;
    });

    const compiled = fixture.nativeElement as HTMLElement;
    const button = compiled.querySelector('button') as HTMLButtonElement;
    button.click();

    expect(retryEmitted).toBe(true);
  });

  it('should render card with correct styling', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const card = compiled.querySelector('.card');

    expect(card).toBeTruthy();
    expect(card?.classList.contains('max-w-md')).toBe(true);
    expect(card?.classList.contains('mx-auto')).toBe(true);
    expect(card?.classList.contains('text-center')).toBe(true);
  });

  it('should render heading', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const heading = compiled.querySelector('h3');

    expect(heading?.textContent?.trim()).toBe('Erro ao carregar');
  });

  it('should meet minimum touch target size for button', () => {
    fixture.componentRef.setInput('message', 'Test error');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const button = compiled.querySelector('button');

    // btn-primary class includes min-h-touch and min-w-touch (44px)
    expect(button?.classList.contains('btn-primary')).toBe(true);
  });
});
