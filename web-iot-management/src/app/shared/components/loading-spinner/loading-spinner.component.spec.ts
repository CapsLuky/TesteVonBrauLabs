import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { LoadingSpinnerComponent } from './loading-spinner.component';

describe('LoadingSpinnerComponent', () => {
  let component: LoadingSpinnerComponent;
  let fixture: ComponentFixture<LoadingSpinnerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoadingSpinnerComponent],
      providers: [provideZonelessChangeDetection()]
    }).compileComponents();

    fixture = TestBed.createComponent(LoadingSpinnerComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render spinner with correct Tailwind classes', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const spinner = compiled.querySelector('.animate-spin');

    expect(spinner).toBeTruthy();
    expect(spinner?.classList.contains('rounded-full')).toBe(true);
    expect(spinner?.classList.contains('border-b-2')).toBe(true);
    expect(spinner?.classList.contains('border-primary-600')).toBe(true);
  });

  it('should render spinner with correct dimensions', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const spinner = compiled.querySelector('.animate-spin');

    expect(spinner?.classList.contains('h-12')).toBe(true);
    expect(spinner?.classList.contains('w-12')).toBe(true);
  });

  it('should center spinner in container', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const container = compiled.querySelector('.flex');

    expect(container?.classList.contains('items-center')).toBe(true);
    expect(container?.classList.contains('justify-center')).toBe(true);
  });
});
