import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Study } from './study';
import {
  createMockCardService,
  createMockDbService,
  createMockDeckCardService,
  createMockDeckChildService,
  createMockDeckService,
} from '../../../test/mocks';
import { createMockCardProgressService } from '../../../test/mocks/card-progress.service.mock';
import {
  createBlock,
  createCard,
  createDeck,
  createDeckCard,
  createDeckChild,
} from '../../../test/factories';
import { MatDialog } from '@angular/material/dialog';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { DeckService } from '../../features/decks/services/deck.service';
import { DbService } from '../../core/services';
import { CardService } from '../../features/cards/services/card.service';
import { DeckChildService } from '../../features/deck-children/services/deck-child.service';
import { DeckCardService } from '../../features/deck-cards/services/deck-card.service';
import { CardProgressService } from '../../features/card-progress/services/card-progress.service';
import { HarnessLoader } from '@angular/cdk/testing';
import { DeckContext } from '../../features/card-progress/models';
import { createProgress } from '../../../test/factories/card-progress.factory';
import { firstValueFrom, of } from 'rxjs';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { CustomReviewDialog } from '../../shared/dialogs/custom-review-dialog/custom-review-dialog';
import { MatExpansionPanelHarness } from '@angular/material/expansion/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { MatButtonHarness } from '@angular/material/button/testing';
import { DeckCard } from '../../features/deck-cards/models';
import { Deck } from '../../features/decks/models';

describe('Study', () => {
  let component: Study;
  let fixture: ComponentFixture<Study>;
  let dbService: ReturnType<typeof createMockDbService>;
  let deckService: ReturnType<typeof createMockDeckService>;
  let cardService: ReturnType<typeof createMockCardService>;
  let deckChildService: ReturnType<typeof createMockDeckChildService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;
  let progressService: ReturnType<typeof createMockCardProgressService>;

  let initialDeckCard: DeckCard;

  let dialog: {
    open: ReturnType<typeof vi.fn>;
  };

  async function setup(initialDecks?: Deck[]) {
    const deckId = crypto.randomUUID();
    const cardId = crypto.randomUUID();

    const decks = initialDecks ?? [createDeck({ id: deckId })];

    initialDeckCard = createDeckCard({ cardId: cardId, deckId: deckId });

    deckService = createMockDeckService(decks);
    dbService = createMockDbService();
    cardService = createMockCardService(
      [createCard({ id: cardId })],
      [
        createBlock({ cardId: cardId, side: 'Front' }),
        createBlock({ cardId: cardId, side: 'Back' }),
      ],
    );
    deckChildService = createMockDeckChildService([createDeckChild({ parentDeckId: deckId })]);
    deckCardService = createMockDeckCardService([initialDeckCard]);
    progressService = createMockCardProgressService([]);

    dialog = {
      open: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [Study],
      providers: [
        { provide: DeckService, useValue: deckService },
        { provide: DbService, useValue: dbService },
        { provide: CardService, useValue: cardService },
        { provide: DeckChildService, useValue: deckChildService },
        { provide: DeckCardService, useValue: deckCardService },
        { provide: CardProgressService, useValue: progressService },
      ],
    })
      .overrideProvider(MatDialog, { useValue: dialog })
      .compileComponents();

    fixture = TestBed.createComponent(Study);
    component = fixture.componentInstance;

    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  describe('Study Logic', () => {
    beforeEach(async () => {
      await setup();
    });

    it('creates', () => {
      expect(component).toBeTruthy();
    });

    it('selects the first deck on initialization', () => {
      expect(component.selectedDeck()).toEqual(component.decks()[0]);
    });

    it('loads cards for a regular deck', () => {
      const deck = component.decks()[0];

      component.changeDeck(deck);

      expect(deckCardService.getDeckCardsByDeck).toHaveBeenCalledWith(deck.id);
      expect(progressService.getDeckProgress).toHaveBeenCalledWith(deck.id, DeckContext.DeckOnly);

      expect(component.selectedSubDeck()).toBeNull();
      expect(component.selectedDeckCards()).toHaveLength(1);
      expect(component.selectedDeckCard()).toEqual(component.selectedDeckCards()[0]);
    });

    it('loads the selected card', () => {
      const deckCard = component.selectedDeckCard()!;
      const card = createCard({ id: deckCard.cardId });

      cardService.getCard.mockReturnValue(card);

      component.changeCardValues();

      expect(cardService.getCard).toHaveBeenCalledWith(deckCard.cardId);
      expect(cardService.getBlocks).toHaveBeenCalledWith(deckCard.cardId);
      expect(component.selectedCard()?.id).toBe(deckCard.cardId);
    });

    it('clears card state when there is no selected deck card', () => {
      component.selectedCard.set(createCard());
      component.selectedFront.set(createBlock());
      component.selectedBack.set(createBlock());

      component.selectedProgresses.set([createProgress()]);

      component.selectedDeckCard.set(null);

      component.changeCardValues();

      expect(component.selectedCard()).toBeNull();
      expect(component.selectedFront()).toBeNull();
      expect(component.selectedBack()).toBeNull();
      expect(component.selectedProgress()).toBeNull();
    });

    it('includes cards with no progress in the study queue', () => {
      const deck = component.decks()[0];

      progressService.getDeckProgress.mockReturnValue([]);

      component.changeValues(deck.id);

      expect(component.selectedDeckCards()).toHaveLength(1);
    });

    it('includes cards whose progress is due', () => {
      const deck = component.decks()[0];

      const progress = createProgress({
        cardId: initialDeckCard.cardId,
        deckId: deck.id,
        deckListId: DeckContext.DeckOnly,
        nextReview: new Date(Date.now() - 60_000),
      });

      progressService.getDeckProgress.mockReturnValue([progress]);

      component.changeValues(deck.id);

      expect(component.selectedDeckCards()).toContainEqual(initialDeckCard);
      expect(component.selectedProgress()).toEqual(progress);
    });

    it('excludes cards whose progress is not due', () => {
      const deck = component.decks()[0];

      const progress = createProgress({
        cardId: initialDeckCard.cardId,
        deckId: deck.id,
        deckListId: DeckContext.DeckOnly,
        nextReview: new Date(Date.now() + 60_000),
      });

      progressService.getDeckProgress.mockReturnValue([progress]);

      component.changeValues(deck.id);

      expect(component.selectedDeckCards()).toEqual([]);
      expect(component.selectedDeckCard()).toBeNull();
      expect(component.selectedCard()).toBeNull();
    });

    it('selects the first child deck when a deck list is selected', () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        type: 'DeckList',
      });

      const childDeck = createDeck({
        id: crypto.randomUUID(),
        type: 'Deck',
      });

      component.decks.set([deckList, childDeck]);

      deckChildService.getDeckChildrenByParent.mockReturnValue([
        createDeckChild({
          parentDeckId: deckList.id,
          childDeckId: childDeck.id,
        }),
      ]);

      deckCardService.getDeckCardsByDeck.mockReturnValue([]);

      component.changeDeck(deckList);

      expect(component.selectedDeck()).toEqual(deckList);
      expect(component.subDecks()).toEqual([childDeck]);
      expect(component.selectedSubDeck()).toEqual(childDeck);

      expect(progressService.getDeckProgress).toHaveBeenCalledWith(childDeck.id, deckList.id);

      expect(deckCardService.getDeckCardsByDeck).toHaveBeenCalledWith(childDeck.id);
    });

    it('clears study state when a deck list has no child decks', () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        type: 'DeckList',
      });

      component.decks.set([deckList]);

      component.selectedDeckCards.set([createDeckCard()]);
      component.selectedDeckCard.set(component.selectedDeckCards()[0]);
      component.selectedCard.set(createCard());

      deckChildService.getDeckChildrenByParent.mockReturnValue([]);

      component.changeDeck(deckList);

      expect(component.subDecks()).toEqual([]);
      expect(component.selectedSubDeck()).toBeNull();
      expect(component.selectedDeckCards()).toEqual([]);
      expect(component.selectedDeckCard()).toBeNull();
      expect(component.selectedCard()).toBeNull();
    });

    it('changes the selected subdeck and reloads its study state', () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        type: 'DeckList',
      });

      const subDeck = createDeck({
        id: crypto.randomUUID(),
        type: 'Deck',
      });

      component.selectedDeck.set(deckList);

      component.changeSubDeck(subDeck);

      expect(component.selectedSubDeck()).toEqual(subDeck);

      expect(progressService.getDeckProgress).toHaveBeenCalledWith(subDeck.id, deckList.id);

      expect(deckCardService.getDeckCardsByDeck).toHaveBeenCalledWith(subDeck.id);
    });

    it('moves to the next card', () => {
      const deckId = component.selectedDeck()!.id;

      const first = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      const second = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      component.selectedDeckCards.set([first, second]);
      component.selectedDeckCard.set(first);

      cardService.getCard.mockImplementation((id: string) => createCard({ id }));
      cardService.getBlocks.mockReturnValue([]);

      component.goToPosition(1);

      expect(component.selectedDeckCard()).toEqual(second);
    });

    it('wraps from the last card to the first card', () => {
      const deckId = component.selectedDeck()!.id;

      const first = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      const second = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      component.selectedDeckCards.set([first, second]);
      component.selectedDeckCard.set(second);

      cardService.getCard.mockImplementation((id: string) => createCard({ id }));
      cardService.getBlocks.mockReturnValue([]);

      component.goToPosition(1);

      expect(component.selectedDeckCard()).toEqual(first);
    });

    it('wraps from the first card to the last card', () => {
      const deckId = component.selectedDeck()!.id;

      const first = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      const second = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      component.selectedDeckCards.set([first, second]);
      component.selectedDeckCard.set(first);

      cardService.getCard.mockImplementation((id: string) => createCard({ id }));
      cardService.getBlocks.mockReturnValue([]);

      component.goToPosition(-1);

      expect(component.selectedDeckCard()).toEqual(second);
    });

    it('returns to the first card when position increment is zero', () => {
      const deckId = component.selectedDeck()!.id;

      const first = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      const second = createDeckCard({
        cardId: crypto.randomUUID(),
        deckId,
      });

      component.selectedDeckCards.set([first, second]);
      component.selectedDeckCard.set(second);

      cardService.getCard.mockImplementation((id: string) => createCard({ id }));
      cardService.getBlocks.mockReturnValue([]);

      component.goToPosition(0);

      expect(component.selectedDeckCard()).toEqual(first);
    });

    it('does nothing when navigating an empty study queue', () => {
      component.selectedDeckCards.set([]);
      component.selectedDeckCard.set(null);

      component.goToPosition(1);

      expect(component.selectedDeckCard()).toBeNull();
    });

    it('updates difficulty for the current deck card', () => {
      const originalDeckCard = component.selectedDeckCard()!;

      deckService.edit.mockReturnValue(of(void 0));

      component.setDifficulty('Hard');

      expect(component.selectedDeckCard()).toEqual({
        ...originalDeckCard,
        difficulty: 'Hard',
      });

      expect(deckService.edit).toHaveBeenCalledWith({
        deck: component.selectedDeck(),
        deckCards: [
          expect.objectContaining({
            cardId: originalDeckCard.cardId,
            difficulty: 'Hard',
          }),
        ],
        deckChildren: [],
      });
    });

    it('updates difficulty using the subdeck when studying a deck list', () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        type: 'DeckList',
      });

      const subDeck = createDeck({
        id: crypto.randomUUID(),
        type: 'Deck',
      });

      const deckCard = createDeckCard({
        deckId: subDeck.id,
      });

      component.selectedDeck.set(deckList);
      component.selectedSubDeck.set(subDeck);
      component.selectedDeckCards.set([deckCard]);
      component.selectedDeckCard.set(deckCard);

      deckService.edit.mockReturnValue(of(void 0));

      component.setDifficulty('Hard');

      expect(component.selectedDeckCard()?.difficulty).toBe('Hard');

      expect(deckService.edit).toHaveBeenCalledWith({
        deck: subDeck,
        deckCards: [
          expect.objectContaining({
            cardId: deckCard.cardId,
            difficulty: 'Hard',
          }),
        ],
        deckChildren: [],
      });
    });

    it('resets regular deck progress', async () => {
      progressService.reset.mockReturnValue(of(void 0));

      await firstValueFrom(component.resetProgress());

      const time = new Date();

      expect(progressService.reset).toHaveBeenCalledOnce();

      const request = progressService.reset.mock.calls[0][0];

      expect(request.deckId).toBe(component.selectedDeck()!.id);
      expect(request.deckListId).toBe(DeckContext.DeckOnly);

      expect(request.nextReview.getTime()).toBeLessThanOrEqual(time.getTime());
    });

    it('resets progress using the deck list context', async () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        type: 'DeckList',
      });

      const subDeck = createDeck({
        id: crypto.randomUUID(),
        type: 'Deck',
      });

      component.selectedDeck.set(deckList);
      component.selectedSubDeck.set(subDeck);

      progressService.reset.mockReturnValue(of(void 0));

      await firstValueFrom(component.resetProgress());

      expect(progressService.reset).toHaveBeenCalledWith(
        expect.objectContaining({
          deckId: subDeck.id,
          deckListId: deckList.id,
        }),
      );
    });

    it('creates new progress when reviewing a card without progress', async () => {
      const deck = component.decks()[0];
      const card = createCard();

      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      component.selectedDeck.set(deck);
      component.selectedSubDeck.set(null);
      component.selectedDeckCard.set(deckCard);
      component.selectedDeckCards.set([deckCard]);
      component.selectedCard.set(card);
      component.selectedProgresses.set([]);

      progressService.review.mockReturnValue(of(void 0));

      await firstValueFrom(component.setNextReview(5, 'Minutes'));

      expect(progressService.review).toHaveBeenCalledOnce();

      const request = progressService.review.mock.calls[0][0];

      expect(request.progress).toEqual(
        expect.objectContaining({
          cardId: card.id,
          deckId: deck.id,
          deckListId: DeckContext.DeckOnly,
          interval: 5,
          intervalUnit: 'Minutes',
          reviewCount: 1,
        }),
      );

      expect(request.progress.id).toBeTruthy();
      expect(request.progress.lastReviewed).toBeInstanceOf(Date);
      expect(request.progress.nextReview).toBeInstanceOf(Date);
    });

    it('updates existing progress when reviewing a previously reviewed card', async () => {
      const deck = component.selectedDeck()!;
      const card = createCard();

      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      const progress = createProgress({
        cardId: card.id,
        deckId: deck.id,
        deckListId: DeckContext.DeckOnly,
        reviewCount: 4,
      });

      component.selectedCard.set(card);
      component.selectedDeckCard.set(deckCard);
      component.selectedDeckCards.set([deckCard]);
      component.selectedProgresses.set([progress]);

      expect(component.selectedProgress()).toEqual(progress);

      progressService.review.mockReturnValue(of(void 0));

      await firstValueFrom(component.setNextReview(1, 'Days'));

      const request = progressService.review.mock.calls[0][0];

      expect(request.progress.id).toBe(progress.id);
      expect(request.progress.reviewCount).toBe(5);
      expect(request.progress.interval).toBe(1);
      expect(request.progress.intervalUnit).toBe('Days');
    });

    it('updates local progress after a successful review', async () => {
      const deck = component.decks()[0];
      const card = createCard();

      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      component.selectedDeck.set(deck);
      component.selectedSubDeck.set(null);
      component.selectedDeckCard.set(deckCard);
      component.selectedDeckCards.set([deckCard]);
      component.selectedCard.set(card);
      component.selectedProgresses.set([]);

      progressService.review.mockReturnValue(of(void 0));

      await firstValueFrom(component.setNextReview(1, 'Hours'));

      expect(component.selectedProgresses()).toHaveLength(1);

      expect(component.selectedProgresses()[0]).toEqual(
        expect.objectContaining({
          cardId: card.id,
          interval: 1,
          intervalUnit: 'Hours',
          reviewCount: 1,
        }),
      );
    });

    it('removes a reviewed card from the current study queue', async () => {
      const deck = component.decks()[0];
      const card = createCard();

      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      component.selectedDeck.set(deck);
      component.selectedSubDeck.set(null);
      component.selectedDeckCard.set(deckCard);
      component.selectedDeckCards.set([deckCard]);
      component.selectedCard.set(card);
      component.selectedProgresses.set([]);

      progressService.review.mockReturnValue(of(void 0));

      const reviewedCard = component.selectedDeckCard()!;

      await firstValueFrom(component.setNextReview(1, 'Days'));

      expect(component.selectedDeckCards().some((x) => x.cardId === reviewedCard.cardId)).toBe(
        false,
      );
    });

    it('selects the next available card after review', async () => {
      const deck = component.selectedDeck()!;

      const firstCardId = crypto.randomUUID();
      const secondCardId = crypto.randomUUID();

      const first = createDeckCard({
        deckId: deck.id,
        cardId: firstCardId,
      });

      const second = createDeckCard({
        deckId: deck.id,
        cardId: secondCardId,
      });

      component.selectedDeckCards.set([first, second]);
      component.selectedDeckCard.set(first);

      cardService.getCard.mockImplementation((id: string) => createCard({ id }));

      cardService.getBlocks.mockReturnValue([]);

      component.changeCardValues();

      progressService.review.mockReturnValue(of(void 0));

      await firstValueFrom(component.setNextReview(1, 'Days'));

      expect(component.selectedDeckCards()).toEqual([second]);
      expect(component.selectedDeckCard()).toEqual(second);
      expect(component.selectedCard()?.id).toBe(secondCardId);
    });

    it('clears the current card after reviewing the last due card', async () => {
      const deck = component.decks()[0];
      const card = createCard();

      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      component.selectedDeck.set(deck);
      component.selectedSubDeck.set(null);
      component.selectedDeckCard.set(deckCard);
      component.selectedDeckCards.set([deckCard]);
      component.selectedCard.set(card);
      component.selectedProgresses.set([]);

      progressService.review.mockReturnValue(of(void 0));

      await firstValueFrom(component.setNextReview(1, 'Days'));

      expect(component.selectedDeckCards()).toEqual([]);
      expect(component.selectedDeckCard()).toBeNull();
      expect(component.selectedCard()).toBeNull();
      expect(component.selectedFront()).toBeNull();
      expect(component.selectedBack()).toBeNull();
      expect(component.selectedProgress()).toBeNull();
    });

    it('opens the reset warning dialog', () => {
      const deck = component.decks()[0];
      const card = createCard();
      const deckCard = createDeckCard({
        cardId: card.id,
        deckId: deck.id,
      });

      component.selectedDeck.set(deck);
      component.selectedSubDeck.set(null);
      component.selectedDeckCard.set(deckCard);
      component.selectedCard.set(card);
      component.selectedProgresses.set([]);

      const afterClosed = vi.fn().mockReturnValue(of(false));

      dialog.open.mockReturnValue({
        afterClosed,
        close: vi.fn(),
      });

      component.resetProgressWarning();

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question: 'Are you sure you want to reset the deck progress?',
          title: 'Reset Progress',
        },
      });
    });

    it('resets progress when the reset warning is confirmed', () => {
      dialog.open.mockReturnValue({
        afterClosed: vi.fn().mockReturnValue(of(true)),
        close: vi.fn(),
      });

      progressService.reset.mockReturnValue(of(void 0));

      component.resetProgressWarning();

      expect(progressService.reset).toHaveBeenCalledOnce();
    });

    it('does not reset progress when the reset warning is cancelled', () => {
      dialog.open.mockReturnValue({
        afterClosed: vi.fn().mockReturnValue(of(false)),
        close: vi.fn(),
      });

      component.resetProgressWarning();

      expect(progressService.reset).not.toHaveBeenCalled();
    });

    it('opens the custom review dialog and applies the selected interval', () => {
      const card = createCard();
      component.selectedCard.set(card);

      dialog.open.mockReturnValue({
        afterClosed: vi.fn().mockReturnValue(
          of({
            interval: 3,
            intervalUnit: 'Hours',
          }),
        ),
        close: vi.fn(),
      });

      progressService.review.mockReturnValue(of(void 0));

      component.customNextReview();

      expect(dialog.open).toHaveBeenCalledWith(CustomReviewDialog);

      expect(progressService.review).toHaveBeenCalledWith(
        expect.objectContaining({
          progress: expect.objectContaining({
            interval: 3,
            intervalUnit: 'Hours',
          }),
        }),
      );
    });

    it('does not review when the custom review dialog is cancelled', () => {
      dialog.open.mockReturnValue({
        afterClosed: vi.fn().mockReturnValue(of(undefined)),
        close: vi.fn(),
      });

      component.customNextReview();

      expect(progressService.review).not.toHaveBeenCalled();
    });
  });

  describe('Study UI logic', () => {
    let loader: HarnessLoader;

    beforeEach(async () => {
      await fixture.whenStable();
    });

    it('displays the selected back when the expansion panel is opened', async () => {
      loader = await setup();

      const panel = await loader.getHarness(MatExpansionPanelHarness);

      await panel.expand();

      fixture.detectChanges();

      const content = fixture.nativeElement.querySelector('mat-expansion-panel p');

      expect(content.textContent.trim()).toBe(component.selectedBack()?.textValue ?? '');
    });

    it('changes the selected deck from the deck select', async () => {
      const firstDeck = createDeck({
        id: crypto.randomUUID(),
        name: 'First Deck',
      });

      const secondDeck = createDeck({
        id: crypto.randomUUID(),
        name: 'Second Deck',
      });

      loader = await setup([firstDeck, secondDeck]);

      const selects = await loader.getAllHarnesses(MatSelectHarness);

      const deckSelect = selects[0];

      expect(await deckSelect.getValueText()).toBe(firstDeck.name);

      await deckSelect.open();
      await deckSelect.clickOptions({
        text: secondDeck.name,
      });

      expect(component.selectedDeck()).toEqual(secondDeck);
    });

    it('shows the subdeck selector for a deck list', async () => {
      const deckList = createDeck({
        id: crypto.randomUUID(),
        name: 'Deck List',
        type: 'DeckList',
      });

      const subDeck = createDeck({
        id: crypto.randomUUID(),
        name: 'Subdeck',
        type: 'Deck',
      });

      loader = await setup([deckList, subDeck]);

      deckChildService.getDeckChildrenByParent.mockReturnValue([
        createDeckChild({
          parentDeckId: deckList.id,
          childDeckId: subDeck.id,
        }),
      ]);

      deckCardService.getDeckCardsByDeck.mockReturnValue([]);

      fixture.detectChanges();
      await fixture.whenStable();

      const selects = await loader.getAllHarnesses(MatSelectHarness);

      expect(selects).toHaveLength(1);
    });

    it('changes difficulty from the difficulty select', async () => {
      loader = await setup();

      const selects = await loader.getAllHarnesses(MatSelectHarness);

      const difficultySelect = selects.at(-1)!;

      await difficultySelect.open();
      await difficultySelect.clickOptions({
        text: 'Hard',
      });

      expect(component.selectedDeckCard()?.difficulty).toBe('Hard');

      expect(deckService.edit).toHaveBeenCalled();
    });

    it('reviews the card for one day when Day is clicked', async () => {
      loader = await setup();

      const card = createCard();
      component.selectedCard.set(card);

      progressService.review.mockReturnValue(of(void 0));

      const buttons = await loader.getAllHarnesses(MatButtonHarness);

      const texts = await Promise.all(buttons.map((button) => button.getText()));

      const index = texts.indexOf('Day');

      expect(index).toBeGreaterThanOrEqual(0);

      await buttons[index].click();

      expect(progressService.review).toHaveBeenCalledWith(
        expect.objectContaining({
          progress: expect.objectContaining({
            interval: 1,
            intervalUnit: 'Days',
          }),
        }),
      );
    });

    it('opens the custom review dialog when Custom is clicked', async () => {
      loader = await setup();

      dialog.open.mockReturnValue({
        afterClosed: vi.fn().mockReturnValue(of(undefined)),
        close: vi.fn(),
      });

      const buttons = await loader.getAllHarnesses(MatButtonHarness);

      const texts = await Promise.all(buttons.map((button) => button.getText()));

      const index = texts.indexOf('Custom');

      expect(index).toBeGreaterThanOrEqual(0);

      await buttons[index].click();

      expect(dialog.open).toHaveBeenCalledWith(CustomReviewDialog);
    });

    it('displays the current card position', () => {
      const position = fixture.nativeElement.querySelector('.position-row');

      expect(position.textContent.trim()).toContain('1 / 1');
    });

    it('displays the empty study message when there are no due cards', async () => {
      loader = await setup();

      const deck = component.selectedDeck()!;

      const deckCard = createDeckCard({
        deckId: deck.id,
        cardId: crypto.randomUUID(),
      });

      const progress = createProgress({
        cardId: deckCard.cardId,
        deckId: deck.id,
        deckListId: DeckContext.DeckOnly,
        nextReview: new Date(Date.now() + 60_000),
      });

      deckCardService.getDeckCardsByDeck.mockReturnValue([deckCard]);

      progressService.getDeckProgress.mockReturnValue([progress]);

      component.changeValues(deck.id);

      fixture.detectChanges();
      await fixture.whenStable();

      const message = fixture.nativeElement.querySelector('.empty-message');

      expect(message?.textContent.trim()).toBe('No cards to study.');
    });
  });
});
