import { HttpClient, provideHttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';

interface Session {
  user: { name: string | null } | null;
  logoutToken: string | null;
  auth0Configured: boolean;
}

type AccessState =
  | { status: 'checking' | 'error' | 'setup-required' | 'signed-out' }
  | { status: 'signed-in'; name: string | null; logoutToken: string };

@Component({
  selector: 'cruce-login',
  templateUrl: './login.html',
})
class LoginPage {
  private readonly http = inject(HttpClient);

  protected readonly access = signal<AccessState>({ status: 'checking' });
  protected readonly loginFailed = new URLSearchParams(location.search).get('acceso') === 'error';

  constructor() {
    this.checkSession();
  }

  protected checkSession(): void {
    this.access.set({ status: 'checking' });
    this.http.get<Session>('/api/session').subscribe({
      next: ({ user, logoutToken, auth0Configured }) => {
        if (!user) {
          this.access.set({ status: auth0Configured ? 'signed-out' : 'setup-required' });
          return;
        }

        this.access.set(logoutToken
          ? { status: 'signed-in', name: user.name, logoutToken }
          : { status: 'error' });
      },
      error: () => this.access.set({ status: 'error' }),
    });
  }
}

bootstrapApplication(LoginPage, { providers: [provideHttpClient()] })
  .catch((error: unknown) => console.error(error));
