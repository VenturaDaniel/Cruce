import { HttpClient, provideHttpClient } from '@angular/common/http';
import { Component, inject, signal, LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import spanish from '@angular/common/locales/es';
import { bootstrapApplication } from '@angular/platform-browser';
import { Dashboard } from './dashboard';
import { Icon } from './icon';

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
  imports: [Dashboard, Icon],
  templateUrl: './login.html',
})
class LoginPage {
  protected readonly dark = signal(document.documentElement.classList.contains('dark'));
  protected toggleTheme(): void {
    this.dark.update(value => !value);
    document.documentElement.classList.toggle('dark', this.dark());
    try { localStorage.setItem('cruce-theme', this.dark() ? 'dark' : 'light'); } catch { /* Theme still works without storage. */ }
  }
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

registerLocaleData(spanish);
bootstrapApplication(LoginPage, { providers: [provideHttpClient(), { provide: LOCALE_ID, useValue: 'es-PE' }] })
  .catch((error: unknown) => console.error(error));
