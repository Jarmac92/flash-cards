import { Routes } from '@angular/router';
import { Layout } from './layout/layout';
import { CardManagement } from './features/card-management/components/card-management/card-management';
import { DeckManagement } from './features/deck-management/components/deck-management/deck-management';
import { Study } from './features/study/components/study/study';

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
