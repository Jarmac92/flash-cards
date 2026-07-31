import { Routes } from '@angular/router';
import { Layout } from './layout/layout';
import { CardManagement } from './pages/card-management/card-management';
import { DeckManagement } from './pages/deck-management/deck-management';
import { Study } from './pages/study/study';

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
        component: CardManagement,
      },
      {
        path: 'decks',
        component: DeckManagement,
      },
      {
        path: 'study',
        component: Study,
      },
    ],
  },
];
