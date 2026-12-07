import { Routes } from '@angular/router';
import { Layout } from './layout/layout';

export const routes: Routes = [
  {
    path: '',
    component: Layout,
    children: [
      {
        path: '',
        redirectTo: 'study',
        pathMatch: 'full',
      },
      {
        path: 'cards',
        loadComponent: () =>
            import('./pages/card-management/card-management')
                .then(m => m.CardManagement)
      },
      {
        path: 'decks',
        loadComponent: () =>
            import('./pages/deck-management/deck-management')
                .then(m => m.DeckManagement)
      },
      {
        path: 'study',
        loadComponent: () =>
            import('./pages/study/study').then(m => m.Study)
      },
      {
        path: 'sync',
        loadComponent: () =>
            import('./pages/sync/sync').then(m => m.Sync)
      }
    ],
  },
];
