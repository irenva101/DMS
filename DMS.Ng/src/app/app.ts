import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  // Name of a module that isn't built yet; its sidebar item shows a "dolazi uskoro" toast instead of opening a page
  protected readonly comingSoon = signal<string | null>(null);
  private comingSoonTimer?: ReturnType<typeof setTimeout>;

  protected showComingSoon(module: string): void {
    this.comingSoon.set(module);
    clearTimeout(this.comingSoonTimer);
    this.comingSoonTimer = setTimeout(() => this.comingSoon.set(null), 4000);
  }
}
