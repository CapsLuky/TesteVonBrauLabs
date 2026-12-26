import { TestBed } from '@angular/core/testing';
import { provideHttpClient, withXhr } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { firstValueFrom } from 'rxjs';

describe('JWT sessions', () => {
  const token = (seconds = 60) =>
    'header.' + btoa(JSON.stringify({ exp: Date.now() / 1000 + seconds })) + '.signature';
  const service = () => TestBed.inject(AuthService);
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withXhr()), provideHttpClientTesting()],
    });
  });
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    sessionStorage.clear();
  });
  function login(username = 'tester', password = 'fixture', ok = true) {
    const result = firstValueFrom(service().login(username, password));
    const request = TestBed.inject(HttpTestingController).expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ username, password });
    if (ok) request.flush({ token: token() });
    else request.flush(null, { status: 401, statusText: 'Unauthorized' });
    return result;
  }
  it.each([
    ['', ''],
    ['tester', 'wrong'],
    ['other', 'fixture'],
    ['TESTER', 'fixture'],
    [' tester ', 'fixture'],
    ['#?', '!'],
  ])('clears a previous session after rejection for %s', async (u, p) => {
    await login();
    expect(await login(u, p, false)).toBe(false);
    expect(service().getAuthHeader()).toBe('');
    expect(service().currentUser()).toBeNull();
    expect(service().isAuthenticated()).toBe(false);
    expect(sessionStorage.length).toBe(0);
  });
  it.each(['', 'invalid', token(-10)])('discards invalid storage %s', (value) => {
    sessionStorage.setItem('current_user', 'tester');
    sessionStorage.setItem('jwt_token', value);
    expect(service().isAuthenticated()).toBe(false);
    expect(service().getToken()).toBeNull();
  });
  it('restores a valid session', () => {
    const jwt = token();
    sessionStorage.setItem('current_user', 'tester');
    sessionStorage.setItem('jwt_token', jwt);
    expect(service().isAuthenticated()).toBe(true);
    expect(service().getAuthHeader()).toBe('Bearer ' + jwt);
  });
  it('persists only session data, updates readonly signals and supports repeated logout', async () => {
    expect(service().getAuthHeader()).toBe('');
    expect(await login()).toBe(true);
    expect(service().currentUser()).toBe('tester');
    expect(service().isAuthenticated()).toBe(true);
    expect(service().isAuthenticated).not.toHaveProperty('set');
    expect(sessionStorage.getItem('current_user')).toBe('tester');
    expect(sessionStorage.length).toBe(2);
    const header = service().getAuthHeader();
    expect(header).toBe('Bearer ' + sessionStorage.getItem('jwt_token'));
    expect(service().getAuthHeader()).toBe(header);
    service().logout();
    service().logout();
    expect(service().isAuthenticated()).toBe(false);
    expect(service().currentUser()).toBeNull();
    expect(sessionStorage.length).toBe(0);
  });
});
