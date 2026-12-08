import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthService } from './auth/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  // The login page is shown without the sidebar
  protected readonly isLoginPage = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url.startsWith('/login'))
    ),
    // Before the first navigation ends, so a reload of /login doesn't flash the sidebar
    { initialValue: location.pathname.startsWith('/login') }
  );

  // Name of a module that isn't built yet; its sidebar item shows a "dolazi uskoro" toast instead of opening a page
  protected readonly comingSoon = signal<string | null>(null);
  private comingSoonTimer?: ReturnType<typeof setTimeout>;

  protected showComingSoon(module: string): void {
    this.comingSoon.set(module);
    clearTimeout(this.comingSoonTimer);
    this.comingSoonTimer = setTimeout(() => this.comingSoon.set(null), 4000);
  }
}
