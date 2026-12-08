import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { Client, LoginDataIn } from '../api/api-reference';

// Same key as HeadEnd
const TOKEN_KEY = 'token';

interface TokenClaims {
  name: string;
  roleName: string;
  // Seconds since 1970
  exp: number;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly client = inject(Client);
  private readonly router = inject(Router);

  private readonly token = signal(localStorage.getItem(TOKEN_KEY));

  // Shown in the sidebar
  readonly user = computed(() => {
    const token = this.token();
    return token ? readClaims(token) : null;
  });

  get accessToken(): string | null {
    return this.token();
  }

  isLoggedIn(): boolean {
    const user = this.user();
    return !!user && user.exp * 1000 > Date.now();
  }

  login(email: string, password: string): Observable<string> {
    return this.client
      .login(new LoginDataIn({ email, password }))
      .pipe(tap((token) => this.setToken(token)));
  }

  logout(): void {
    this.setToken(null);
    this.router.navigate(['/login']);
  }

  private setToken(token: string | null): void {
    if (token) localStorage.setItem(TOKEN_KEY, token);
    else localStorage.removeItem(TOKEN_KEY);
    this.token.set(token);
  }
}

// The payload is base64url JSON; TextDecoder keeps letters like š and đ in names
function readClaims(token: string): TokenClaims | null {
  try {
    const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes)) as TokenClaims;
  } catch {
    return null;
  }
}
