import { TestBed } from '@angular/core/testing';

import { DeckChildService } from './deck-child.service';
import { createMockDbService, createMockLocalStateService } from '../../../../test/mocks';
import { DbService, LocalStateService } from '../../../core/services';
import { firstValueFrom, of } from 'rxjs';
import { mockDeckChild1 } from '../../../../test/data';

describe('DeckChildService', () => {
  let service: DeckChildService;
  let db: ReturnType<typeof createMockDbService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  beforeEach(() => {
    db = createMockDbService();
    localState = createMockLocalStateService();

    TestBed.configureTestingModule({
      providers: [
        DeckChildService,
        { provide: DbService, useValue: db },
        { provide: LocalStateService, useValue: localState },
      ],
    });
    service = TestBed.inject(DeckChildService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('refreshes deck children from local state', async () => {
    localState.refreshDeckChildren.mockReturnValue(of(void 0));

    await firstValueFrom(service.refresh());

    expect(localState.refreshDeckChildren).toHaveBeenCalledOnce();
  });

  it('gets deck children by parent from local state', () => {
    localState.getDeckChildrenByParent.mockReturnValue([mockDeckChild1]);

    const result = service.getDeckChildrenByParent(mockDeckChild1.parentDeckId);

    expect(localState.getDeckChildrenByParent).toHaveBeenCalledWith(mockDeckChild1.parentDeckId);

    expect(result).toEqual([mockDeckChild1]);
  });
});
