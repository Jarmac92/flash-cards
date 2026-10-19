import { TestBed } from '@angular/core/testing';

import { DeckChildService } from './deck-child.service';
import { createMockDbService, createMockLocalStateService } from '../../../../test/mocks';
import { DbService, LocalStateService } from '../../../core/services';
import { createDeckChild } from '../../../../test/factories';

describe('DeckChildService', () => {
  let service: DeckChildService;
  let db: ReturnType<typeof createMockDbService>;
  let localState: ReturnType<typeof createMockLocalStateService>;

  const mockDeckChild = createDeckChild();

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

  it('gets deck children by parent from local state', () => {
    localState.getDeckChildrenByParent.mockReturnValue([mockDeckChild]);

    const result = service.getDeckChildrenByParent(mockDeckChild.parentDeckId);

    expect(localState.getDeckChildrenByParent).toHaveBeenCalledWith(mockDeckChild.parentDeckId);

    expect(result).toEqual([mockDeckChild]);
  });
});
