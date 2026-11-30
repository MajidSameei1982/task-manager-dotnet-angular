import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSidenav, MatSidenavModule } from '@angular/material/sidenav';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatSidenavModule, MatButtonModule, MatIconModule],
  templateUrl: './shell.component.html',
})
export class ShellComponent {
  private readonly breakpoints = inject(BreakpointObserver);
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthService);

  readonly user = this.auth.user;
  readonly mobile = signal(window.matchMedia('(max-width: 860px)').matches);

  constructor() {
    this.breakpoints
      .observe('(max-width: 860px)')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((state) => this.mobile.set(state.matches));
  }

  closeIfMobile(drawer: MatSidenav): void {
    if (this.mobile()) {
      void drawer.close();
    }
  }

  logout(): void {
    this.auth.logout();
  }
}
