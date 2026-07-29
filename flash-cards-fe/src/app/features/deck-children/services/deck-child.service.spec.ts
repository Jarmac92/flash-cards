import { TestBed } from '@angular/core/testing';

import { DeckChildService } from './deck-child.service';
import { createMockDbService } from '../../../../test/mocks';
import { DbService } from '../../../core/services';
import { firstValueFrom, of } from 'rxjs';
import { mockDeckChild1 } from '../../../../test/data';

describe('DeckChildService', () => {
  let service: DeckChildService;
  let db: ReturnType<typeof createMockDbService>;

  beforeEach(() => {
    db = createMockDbService();

    TestBed.configureTestingModule({
      providers: [
        DeckChildService,
        { provide: DbService, useValue: db },
      ],
    });
    service = TestBed.inject(DeckChildService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes deck children from indexed db', async () => {
    db.getAll.mockImplementation((table: string) => {
      if (table === 'deckChildren') return of([mockDeckChild1]);
      return of([]);
    });

    await firstValueFrom(service.refresh());

    expect(service.getDeckChildrenByParent(mockDeckChild1.parentDeckId)).toEqual([mockDeckChild1]);
  });
});
