import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiException } from '../../api/api-reference';
import { AuthService } from '../auth.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly showPassword = signal(false);
  // Only the look for now; the token is kept until it expires either way
  protected readonly rememberMe = signal(true);
  protected readonly forgotOpen = signal(false);
  protected readonly loggingIn = signal(false);
  protected readonly error = signal<string | null>(null);

  protected login(event: Event): void {
    event.preventDefault();
    if (this.loggingIn()) return;

    const email = this.email().trim();
    if (!email || !this.password()) {
      this.error.set('Upiši email i lozinku.');
      return;
    }

    this.loggingIn.set(true);
    this.error.set(null);
    this.auth.login(email, this.password()).subscribe({
      next: () => this.router.navigate(['/']),
      error: (error: unknown) => {
        this.loggingIn.set(false);
        this.error.set(loginError(error));
      }
    });
  }
}

function loginError(error: unknown): string {
  if (error instanceof ApiException && error.status === 401) return 'Pogrešan email ili lozinka.';
  if (error instanceof ApiException && error.status === 400) return 'Nalog nije aktivan. Obrati se administratoru.';
  return 'Prijava nije uspela. Proveri da li API radi pa pokušaj ponovo.';
}
