import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { Auth, Session } from './auth';
import { authInterceptor } from './auth-interceptor';
import { adminGuard, authGuard, guestGuard } from './guards';

const future = () => new Date(Date.now() + 60_000).toISOString();
const past = () => new Date(Date.now() - 60_000).toISOString();

function session(overrides: Partial<Session> = {}): Session {
  return { token: 'jwt', expiresAt: future(), role: 'Employee', fullName: 'Андрій', ...overrides };
}

function runGuard(guard: typeof authGuard, url = '/admin/employees') {
  return TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
  );
}

describe('Auth', () => {
  let auth: Auth;
  let http: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(Auth);
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => http.verify());

  it('stores session after login', () => {
    auth.login('andrii@demo.local', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(session({ role: 'Admin' }));

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.isAdmin()).toBe(true);
    expect(JSON.parse(localStorage.getItem('session')!).token).toBe('jwt');
  });

  it('treats expired token as unauthenticated', () => {
    auth.session.set(session({ expiresAt: past() }));
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('adds bearer token to api requests only', () => {
    auth.session.set(session());
    const client = TestBed.inject(HttpClient);

    client.get('/api/my/assignments').subscribe();
    client.get('/assets/x.json').subscribe();

    expect(http.expectOne('/api/my/assignments').request.headers.get('Authorization')).toBe(
      'Bearer jwt',
    );
    expect(http.expectOne('/assets/x.json').request.headers.has('Authorization')).toBe(false);
  });

  it('logs out and redirects to login on 401', () => {
    auth.session.set(session());
    TestBed.inject(HttpClient)
      .get('/api/my/assignments')
      .subscribe({ error: () => {} });

    http.expectOne('/api/my/assignments').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.session()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], expect.anything());
  });

  it('does not redirect when login itself returns 401', () => {
    auth.login('x@demo.local', 'bad').subscribe({ error: () => {} });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(router.navigate).not.toHaveBeenCalled();
  });

  describe('guards', () => {
    it('authGuard redirects anonymous user to login with returnUrl', () => {
      const result = runGuard(authGuard) as UrlTree;
      expect(router.serializeUrl(result)).toBe('/login?returnUrl=%2Fadmin%2Femployees');
    });

    it('authGuard flags expired session', () => {
      auth.session.set(session({ expiresAt: past() }));
      const result = runGuard(authGuard) as UrlTree;
      expect(result.queryParams['expired']).toBe('1');
      expect(auth.session()).toBeNull();
    });

    it('adminGuard blocks employee', () => {
      auth.session.set(session());
      const result = runGuard(adminGuard) as UrlTree;
      expect(router.serializeUrl(result)).toBe('/');
    });

    it('adminGuard allows admin', () => {
      auth.session.set(session({ role: 'Admin' }));
      expect(runGuard(adminGuard)).toBe(true);
    });

    it('guestGuard sends authenticated user home', () => {
      auth.session.set(session());
      expect(router.serializeUrl(runGuard(guestGuard) as UrlTree)).toBe('/');
    });
  });
});
