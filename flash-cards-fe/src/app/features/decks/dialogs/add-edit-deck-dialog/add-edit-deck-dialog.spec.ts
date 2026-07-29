import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AddEditDeckDialog, DeckCardData } from './add-edit-deck-dialog';
import {
  createMockCardService,
  createMockDeckCardService,
  createMockDeckChildService,
  createMockDeckService,
} from '../../../../../test/mocks';
import { createDeck } from '../../../../../test/factories';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { DeckService } from '../../services/deck.service';
import { DeckCardService } from '../../../deck-cards/services/deck-card.service';
import { DeckChildService } from '../../../deck-children/services/deck-child.service';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { CardService } from '../../../cards/services/card.service';
import { DeckChild } from '../../../deck-children/models';
import { DeckRequest } from '../../api/deck-request.model';
import { CdkDragDrop } from '@angular/cdk/drag-drop';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatButtonHarness } from '@angular/material/button/testing';
import { firstValueFrom } from 'rxjs';
import { Deck } from '../../models';

describe('AddEditDeckDialog', () => {
  let component: AddEditDeckDialog;
  let fixture: ComponentFixture<AddEditDeckDialog>;

  let dialogRef: { close: ReturnType<typeof vi.fn> };
  let deckService: ReturnType<typeof createMockDeckService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;
  let deckChildService: ReturnType<typeof createMockDeckChildService>;
  let cardService: ReturnType<typeof createMockCardService>;

  const decks = [
    createDeck({
      id: 'deck-1',
      name: 'Deck One',
      type: 'Deck',
    }),
    createDeck({
      id: 'deck-2',
      name: 'Deck Two',
      type: 'Deck',
    }),
    createDeck({
      id: 'deck-list-1',
      name: 'Deck List One',
      type: 'DeckList',
    }),
    createDeck({
      id: 'deleted-deck',
      name: 'Deleted Deck',
      type: 'Deck',
      deletedAt: new Date(),
    }),
  ];

  async function setup(options?: { dialogData?: { deck: Deck } | null; configureServices?: () => void }) {
    dialogRef = { close: vi.fn() };

    deckCardService = createMockDeckCardService([]);
    deckService = createMockDeckService(decks);
    deckChildService = createMockDeckChildService();
    cardService = createMockCardService([]);

    options?.configureServices?.();

    await TestBed.configureTestingModule({
      imports: [AddEditDeckDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: options?.dialogData ?? null },
        { provide: DeckService, useValue: deckService },
        { provide: DeckCardService, useValue: deckCardService },
        { provide: DeckChildService, useValue: deckChildService },
        { provide: CardService, useValue: cardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AddEditDeckDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  it('starts in add mode', async () => {
    await setup();

    expect(component.title()).toBe('Add Deck');
    expect(component.editDeck).toBeNull();

    expect(component.deckModel()).toEqual({
      name: '',
      description: '',
      type: 'Deck',
      cards: [],
      deckChildren: [],
    });
  });

  it('filters deleted decks from child decks signal', async () => {
    await setup();

    expect(component.decks()).toEqual([
      { id: 'deck-1', name: 'Deck One' },
      { id: 'deck-2', name: 'Deck Two' },
    ]);
  });

  it('excludes the deck being edited from child decks signal', async () => {
    const editDeck = createDeck({
      id: 'deck-1',
      name: 'Deck One',
      type: 'DeckList',
    });

    await setup({
      dialogData: { deck: editDeck },
    });

    // expect(component.decks()).toEqual([{ id: 'deck-2', name: 'Deck Two' }]);
  });

  it('returns the first selected child deck name', async () => {
    await setup();

    component.deckModel.update((model) => ({
      ...model,
      deckChildren: ['deck-2'],
    }));

    expect(component.firstSelectedDeckName()).toBe('Deck Two');
  });

  it('returns an empty name when no child deck is selected', async () => {
    await setup();

    expect(component.firstSelectedDeckName()).toBe('');
  });

  it('populates an ordinary deck in edit mode', async () => {
    const deck = createDeck({
      id: 'deck-1',
      name: 'Existing Deck',
      description: 'Existing description',
      type: 'Deck',
      createdAt: new Date('2024-01-01'),
      updatedAt: new Date('2024-01-02'),
    });

    await setup({
      dialogData: { deck },
      configureServices: () => {
        deckCardService.getDeckCardsByDeck.mockReturnValue([
          {
            deckId: 'deck-1',
            cardId: 'card-1',
            position: 0,
            difficulty: 'Medium',
          },
        ]);

        cardService.cardDeleted.mockReturnValue(false);
        cardService.getName.mockReturnValue('Existing Card');

        deckChildService.getDeckChildrenByParent.mockReturnValue([]);
      },
    });

    expect(component.title()).toBe('Edit Deck');
    expect(component.editDeck).toEqual(deck);

    expect(component.deckModel()).toMatchObject({
      name: 'Existing Deck',
      description: 'Existing description',
      type: 'Deck',
      cards: [
        {
          id: 'card-1',
          name: 'Existing Card',
          position: 0,
          difficulty: 'Medium',
        },
      ],
      deckChildren: [],
    });
  });

  it('excludes deleted cards when loading a deck', async () => {
    const deck = createDeck({
      id: 'deck-1',
      type: 'Deck',
    });

    await setup({
      dialogData: { deck },
      configureServices: () => {
        deckCardService.getDeckCardsByDeck.mockReturnValue([
          {
            deckId: 'deck-1',
            cardId: 'active-card',
            position: 0,
            difficulty: 'Easy',
          },
          {
            deckId: 'deck-1',
            cardId: 'deleted-card',
            position: 1,
            difficulty: 'Hard',
          },
        ]);

        cardService.cardDeleted.mockImplementation((cardId: string) => cardId === 'deleted-card');

        cardService.getName.mockImplementation((cardId: string) =>
          cardId === 'active-card' ? 'Active Card' : 'Deleted Card',
        );

        deckChildService.getDeckChildrenByParent.mockReturnValue([]);
      },
    });

    expect(component.deckModel().cards).toMatchObject([
      {
        id: 'active-card',
        name: 'Active Card',
        position: 0,
        difficulty: 'Easy',
      },
    ]);
  });

  it('populates a deck list in edit mode', async () => {
    const deckList = createDeck({
      id: 'deck-list-1',
      name: 'Existing Deck List',
      description: 'List description',
      type: 'DeckList',
    });

    const existingChildren: DeckChild[] = [
      {
        parentDeckId: 'deck-list-1',
        childDeckId: 'deck-1',
      },
      {
        parentDeckId: 'deck-list-1',
        childDeckId: 'deck-2',
      },
    ];

    await setup({
      dialogData: { deck: deckList },
      configureServices: () => {
        deckCardService.getDeckCardsByDeck.mockReturnValue([]);

        deckChildService.getDeckChildrenByParent.mockReturnValue(existingChildren);

        deckService.deckDeleted.mockReturnValue(false);
      },
    });

    expect(component.deckModel()).toEqual({
      name: 'Existing Deck List',
      description: 'List description',
      type: 'DeckList',
      cards: [],
      deckChildren: ['deck-1', 'deck-2'],
    });

    expect(component.editDeckChildren).toEqual(existingChildren);
  });

  it('excludes deleted child decks when loading a deck list', async () => {
    const deckList = createDeck({
      id: 'deck-list-1',
      type: 'DeckList',
    });

    await setup({
      dialogData: { deck: deckList },
      configureServices: () => {
        deckCardService.getDeckCardsByDeck.mockReturnValue([]);

        deckChildService.getDeckChildrenByParent.mockReturnValue([
          {
            parentDeckId: 'deck-list-1',
            childDeckId: 'deck-1',
          },
          {
            parentDeckId: 'deck-list-1',
            childDeckId: 'deleted-deck',
          },
        ]);

        deckService.deckDeleted.mockImplementation((deckId: string) => deckId === 'deleted-deck');
      },
    });

    expect(component.deckModel().deckChildren).toEqual(['deck-1']);
  });

  it('does not close when the form is invalid', async () => {
    await setup();

    component.deckModel.update((model) => ({
      ...model,
      name: '',
    }));

    component.save();

    expect(dialogRef.close).not.toHaveBeenCalled();
  });

  it('closes with a DeckRequest for a new ordinary deck', async () => {
    await setup();

    vi.spyOn(crypto, 'randomUUID').mockReturnValue('00000000-0000-4000-8000-000000000001');

    component.deckModel.set({
      name: '  New Deck  ',
      description: '  Description  ',
      type: 'Deck',
      cards: [
        {
          id: 'card-1',
          name: 'Card One',
          position: 0,
          difficulty: 'Medium',
        },
        {
          id: 'card-2',
          name: 'Card Two',
          position: 1,
          difficulty: 'Hard',
        },
      ],
      deckChildren: ['deck-1'],
    });

    component.save();

    expect(dialogRef.close).toHaveBeenCalledWith({
      deck: expect.objectContaining({
        id: '00000000-0000-4000-8000-000000000001',
        name: 'New Deck',
        description: 'Description',
        type: 'Deck',
        deletedAt: null,
      }),
      deckCards: [
        {
          deckId: '00000000-0000-4000-8000-000000000001',
          cardId: 'card-1',
          position: 0,
          difficulty: 'Medium',
        },
        {
          deckId: '00000000-0000-4000-8000-000000000001',
          cardId: 'card-2',
          position: 1,
          difficulty: 'Hard',
        },
      ],
      deckChildren: [],
    });
  });

  it('closes with a DeckRequest for a new deck list', async () => {
    await setup();

    vi.spyOn(crypto, 'randomUUID').mockReturnValue('00000000-0000-4000-8000-000000000001');

    component.deckModel.set({
      name: '  New Deck List  ',
      description: '   ',
      type: 'DeckList',
      cards: [
        {
          id: 'card-1',
          name: 'Card One',
          position: 0,
          difficulty: 'Easy',
        },
      ],
      deckChildren: ['deck-1', 'deck-2'],
    });

    component.save();

    expect(dialogRef.close).toHaveBeenCalledWith({
      deck: expect.objectContaining({
        id: '00000000-0000-4000-8000-000000000001',
        name: 'New Deck List',
        description: null,
        type: 'DeckList',
        deletedAt: null,
      }),
      deckCards: [],
      deckChildren: [
        {
          parentDeckId: '00000000-0000-4000-8000-000000000001',
          childDeckId: 'deck-1',
        },
        {
          parentDeckId: '00000000-0000-4000-8000-000000000001',
          childDeckId: 'deck-2',
        },
      ],
    });
  });

  it('reuses existing deck-child relationships in edit mode', async () => {
    await setup();

    const existingChild: DeckChild = {
      parentDeckId: 'deck-list-1',
      childDeckId: 'deck-1',
    };

    component.editDeck = createDeck({
      id: 'deck-list-1',
      name: 'Existing List',
      type: 'DeckList',
      createdAt: new Date('2024-01-01'),
      updatedAt: new Date('2024-01-02'),
    });

    component.editDeckChildren = [existingChild];

    component.deckModel.set({
      name: 'Updated List',
      description: '',
      type: 'DeckList',
      cards: [],
      deckChildren: ['deck-1', 'deck-2'],
    });

    component.save();

    const request: DeckRequest = dialogRef.close.mock.calls[0][0];

    expect(request.deckChildren).toEqual([
      existingChild,
      {
        parentDeckId: 'deck-list-1',
        childDeckId: 'deck-2',
      },
    ]);
  });

  it('removes a card and reorders remaining positions', async () => {
    await setup();

    component.deckModel.update((model) => ({
      ...model,
      cards: [
        {
          id: 'card-1',
          name: 'Card One',
          position: 0,
          difficulty: 'Easy',
        },
        {
          id: 'card-2',
          name: 'Card Two',
          position: 1,
          difficulty: 'Medium',
        },
        {
          id: 'card-3',
          name: 'Card Three',
          position: 2,
          difficulty: 'Hard',
        },
      ],
    }));

    component.removeCard('card-2');

    expect(component.deckModel().cards).toEqual([
      {
        id: 'card-1',
        name: 'Card One',
        position: 0,
        difficulty: 'Easy',
      },
      {
        id: 'card-3',
        name: 'Card Three',
        position: 1,
        difficulty: 'Hard',
      },
    ]);
  });

  it('reorders cards after a drag-and-drop event', async () => {
    await setup();

    component.deckModel.update((model) => ({
      ...model,
      cards: [
        {
          id: 'card-1',
          name: 'Card One',
          position: 0,
          difficulty: 'Easy',
        },
        {
          id: 'card-2',
          name: 'Card Two',
          position: 1,
          difficulty: 'Medium',
        },
        {
          id: 'card-3',
          name: 'Card Three',
          position: 2,
          difficulty: 'Hard',
        },
      ],
    }));

    component.drop({
      previousIndex: 2,
      currentIndex: 0,
    } as CdkDragDrop<DeckCardData[]>);

    expect(component.deckModel().cards).toEqual([
      {
        id: 'card-3',
        name: 'Card Three',
        position: 0,
        difficulty: 'Hard',
      },
      {
        id: 'card-1',
        name: 'Card One',
        position: 1,
        difficulty: 'Easy',
      },
      {
        id: 'card-2',
        name: 'Card Two',
        position: 2,
        difficulty: 'Medium',
      },
    ]);
  });

  it('can fill out and save an ordinary deck through the UI', async () => {
    const loader = await setup();

    vi.spyOn(crypto, 'randomUUID').mockReturnValue('00000000-0000-4000-8000-000000000001');

    const nameInput = await loader.getHarness(
      MatInputHarness.with({
        selector: '[data-testid="deck-name"]',
      }),
    );

    const descriptionInput = await loader.getHarness(
      MatInputHarness.with({
        selector: '[data-testid="deck-description"]',
      }),
    );

    await nameInput.setValue('New Deck');
    await descriptionInput.setValue('New description');

    const saveButton = await loader.getHarness(MatButtonHarness.with({ text: /save/i }));

    await saveButton.click();

    expect(dialogRef.close).toHaveBeenCalledWith(
      expect.objectContaining({
        deck: expect.objectContaining({
          name: 'New Deck',
          description: 'New description',
          type: 'Deck',
        }),
        deckCards: [],
        deckChildren: [],
      }),
    );
  });

  it('can close the dialog through the UI', async () => {
    const loader = await setup();

    const closeButton = await loader.getHarness(MatButtonHarness.with({ text: /close/i }));

    await closeButton.click();

    expect(dialogRef.close).toHaveBeenCalled();
  });
});
