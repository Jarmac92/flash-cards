import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AddEditCardDialog } from './add-edit-card-dialog';
import { createMockDeckCardService, createMockDeckService } from '../../../../../test/mocks';
import { createBlock, createCard, createDeck } from '../../../../../test/factories';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { DeckService } from '../../../decks/services/deck.service';
import { DeckCardService } from '../../../deck-cards/services/deck-card.service';
import { DeckCard } from '../../../deck-cards/models';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { MatButtonHarness } from '@angular/material/button/testing';

describe('AddEditCardDialog', () => {
  let component: AddEditCardDialog;
  let fixture: ComponentFixture<AddEditCardDialog>;

  let dialogRef: { close: ReturnType<typeof vi.fn> };
  let deckService: ReturnType<typeof createMockDeckService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;

  const decks = [
    createDeck({ id: 'deck-1', name: 'Deck One' }),
    createDeck({ id: 'deck-2', name: 'Deck Two' }),
    createDeck({ id: 'deleted-deck', name: 'Deleted Deck', deletedAt: new Date() }),
  ];

  async function setup(options?: { dialogData?: any; configureServices?: () => void }) {
    dialogRef = { close: vi.fn() };

    deckCardService = createMockDeckCardService([], {
      getLastPosition: vi.fn(() => 3),
    });
    deckService = createMockDeckService(decks);

    options?.configureServices?.();

    await TestBed.configureTestingModule({
      imports: [AddEditCardDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: options?.dialogData ?? null },
        { provide: DeckService, useValue: deckService },
        { provide: DeckCardService, useValue: deckCardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AddEditCardDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  it('starts in add mode', async () => {
    await setup();

    expect(component.title()).toBe('Add Card');
    expect(component.editCard).toBeNull();
    expect(component.cardModel().name).toBe('');
    expect(component.cardModel().frontType).toBe('Text');
    expect(component.cardModel().backType).toBe('Text');
  });

  it('filters deleted decks from decks signal', async () => {
    await setup();

    expect(component.decks()).toEqual([
      { id: 'deck-1', name: 'Deck One' },
      { id: 'deck-2', name: 'Deck Two' },
    ]);
  });

  it('returns first selected deck name', async () => {
    await setup();

    component.cardModel.update((value) => ({
      ...value,
      decks: ['deck-2'],
    }));

    expect(component.firstSelectedDeckName()).toBe('Deck Two');
  });

  it('populates form in edit mode', async () => {
    const card = createCard({
      id: 'card-1',
      name: 'Existing Card',
      createdAt: new Date('2024-01-01'),
      updatedAt: new Date('2024-01-02'),
    });

    const blocks = [
      createBlock({
        id: 'front-1',
        cardId: 'card-1',
        side: 'Front',
        type: 'Text',
        textValue: 'Front text',
      }),
      createBlock({
        id: 'back-1',
        cardId: 'card-1',
        side: 'Back',
        type: 'Markup',
        textValue: '**Back text**',
      }),
    ];

    await setup({
      dialogData: { card, blocks },
      configureServices: () => {
        deckCardService.getDeckCardsByCard.mockReturnValue([
          {
            cardId: 'card-1',
            deckId: 'deck-1',
            difficulty: 'Medium',
            position: 2,
          },
        ]);
      },
    });

    expect(component.title()).toBe('Edit Card');
    expect(component.editCard).toEqual(card);
    expect(component.cardModel()).toEqual({
      name: 'Existing Card',
      frontType: 'Text',
      frontTextValue: 'Front text',
      backType: 'Markup',
      backTextValue: '**Back text**',
      decks: ['deck-1'],
    });
  });

  it('closes dialog when edit data is missing a front or back block', async () => {
    const card = createCard({
      id: 'card-1',
      name: 'Broken Card',
    });

    await setup({
      dialogData: {
        card,
        blocks: [
          createBlock({
            id: 'front-1',
            cardId: 'card-1',
            side: 'Front',
            type: 'Text',
            textValue: 'Only front',
          }),
        ],
      },
    });

    expect(dialogRef.close).toHaveBeenCalled();
  });

  it('does not close with request when form is invalid', async () => {
    await setup();

    component.cardModel.update((value) => ({
      ...value,
      name: '',
      frontTextValue: '',
      backTextValue: '',
    }));

    component.save();

    expect(dialogRef.close).not.toHaveBeenCalled();
  });

  it('closes with a CardRequest when form is valid in add mode', async () => {
    await setup();

    vi.spyOn(crypto, 'randomUUID')
      .mockReturnValueOnce('card-1-1-1-1')
      .mockReturnValueOnce('front-1-1-1-1')
      .mockReturnValueOnce('back-1-1-1-1');

    component.cardModel.set({
      name: '  New Card  ',
      frontType: 'Text',
      frontTextValue: 'Front value',
      backType: 'Text',
      backTextValue: 'Back value',
      decks: ['deck-1'],
    });

    component.save();

    expect(dialogRef.close).toHaveBeenCalledWith(
      expect.objectContaining({
        card: expect.objectContaining({
          id: 'card-1-1-1-1',
          name: 'New Card',
          deletedAt: null,
        }),
        blocks: [
          expect.objectContaining({
            id: 'front-1-1-1-1',
            cardId: 'card-1-1-1-1',
            side: 'Front',
            textValue: 'Front value',
          }),
          expect.objectContaining({
            id: 'back-1-1-1-1',
            cardId: 'card-1-1-1-1',
            side: 'Back',
            textValue: 'Back value',
          }),
        ],
        deckCards: [
          {
            cardId: 'card-1-1-1-1',
            deckId: 'deck-1',
            difficulty: 'Easy',
            position: 4,
          },
        ],
      }),
    );
  });

  it('reuses existing deck cards in edit mode', async () => {
    await setup();

    const existingDeckCard = {
      cardId: 'card-1',
      deckId: 'deck-1',
      difficulty: 'Medium',
      position: 7,
    } as DeckCard;

    component.editCard = {
      id: 'card-1',
      name: 'Existing Card',
      createdAt: new Date('2024-01-01'),
      updatedAt: new Date('2024-01-02'),
      deletedAt: null,
      version: 1
    };

    component.editFrontBlock = {
      id: 'front-1',
      cardId: 'card-1',
      side: 'Front',
      type: 'Text',
      textValue: 'Old front',
      imageId: null,
    };

    component.editBackBlock = {
      id: 'back-1',
      cardId: 'card-1',
      side: 'Back',
      type: 'Text',
      textValue: 'Old back',
      imageId: null,
    };

    component.editDeckCards = [existingDeckCard];

    component.cardModel.set({
      name: 'Updated Card',
      frontType: 'Text',
      frontTextValue: 'Updated front',
      backType: 'Text',
      backTextValue: 'Updated back',
      decks: ['deck-1'],
    });

    component.save();

    const request = dialogRef.close.mock.calls[0][0];

    expect(request.deckCards).toEqual([existingDeckCard]);
    expect(deckCardService.getLastPosition).not.toHaveBeenCalled();
  });

  it('can fill out and save the dialog through the UI', async () => {
    const loader = await setup();

    vi.spyOn(crypto, 'randomUUID')
      .mockReturnValueOnce('card-1-1-1-1')
      .mockReturnValueOnce('front-1-1-1-1')
      .mockReturnValueOnce('back-1-1-1-1');

    const nameInput = await loader.getHarness(
      MatInputHarness.with({ selector: '[data-testid="card-name"]' }),
    );

    const frontInput = await loader.getHarness(
      MatInputHarness.with({ selector: '[data-testid="front-text"]' }),
    );

    const backInput = await loader.getHarness(
      MatInputHarness.with({ selector: '[data-testid="back-text"]' }),
    );

    await nameInput.setValue('New Card');
    await frontInput.setValue('Front value');
    await backInput.setValue('Back value');

    const select = await loader.getHarness(
      MatSelectHarness.with({ selector: '[data-testid="deck-select"]' }),
    );
    await select.clickOptions({text: 'Deck One'});

    const saveButton = await loader.getHarness(MatButtonHarness.with({ text: /save/i }));

    await saveButton.click();

    expect(dialogRef.close).toHaveBeenCalledWith(
      expect.objectContaining({
        card: expect.objectContaining({
          name: 'New Card',
        }),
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
