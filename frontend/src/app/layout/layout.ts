import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatTabsModule } from '@angular/material/tabs';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterOutlet, RouterLinkWithHref, RouterLinkActive } from '@angular/router';
import { APP_VERSION } from '../app-version';
import { SyncService } from '../core/services';
import { MatBadgeModule } from '@angular/material/badge';

@Component({
  selector: 'app-layout',
  imports: [
    MatToolbarModule,
    MatIconModule,
    MatButtonModule,
    MatTabsModule,
    MatMenuModule,
    RouterOutlet,
    RouterLinkWithHref,
    RouterLinkActive,
    MatSidenavModule,
    MatBadgeModule
  ],
  templateUrl: './layout.html',
  styleUrl: './layout.scss',
})
export class Layout {
  readonly sync = inject(SyncService);

  navigation = [
    { label: 'Study', route: '/study' },
    { label: 'Cards', route: '/cards' },
    { label: 'Decks', route: '/decks' },
  ] as const;

  readonly appVersion = APP_VERSION;
}
