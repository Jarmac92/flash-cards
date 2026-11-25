import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CardManagement } from './card-management';
import {
  createMockCardService,
  createMockDbService,
  createMockDeckCardService,
  createMockDeckService,
} from '../../../test/mocks';
import { CardService } from '../../features/cards/services/card.service';
import { MatDialog } from '@angular/material/dialog';
import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  createBlock,
  createCard,
  createCardRow,
  createDeck,
  createDeckCard,
} from '../../../test/factories';
import { createCardRequest } from '../../../test/factories/card-request.factory';
import { Subject } from 'rxjs';
import { AddEditCardDialog } from '../../features/cards/dialogs/add-edit-card-dialog/add-edit-card-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { DbService } from '../../core/services';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { HarnessLoader } from '@angular/cdk/testing';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatCheckboxHarness } from '@angular/material/checkbox/testing';
import { MatSortHeaderHarness } from '@angular/material/sort/testing';
import { createDialogRef } from '../../../test/components';
import { DeckService } from '../../features/decks/services/deck.service';
import { DeckCardService } from '../../features/deck-cards/services/deck-card.service';

describe('CardManagement', () => {
  let fixture: ComponentFixture<CardManagement>;
  let component: CardManagement;
  let cardService: ReturnType<typeof createMockCardService>;
  let dbService: ReturnType<typeof createMockDbService>;
  let deckService: ReturnType<typeof createMockDeckService>;
  let deckCardService: ReturnType<typeof createMockDeckCardService>;

  let dialog: {
    open: ReturnType<typeof vi.fn>;
  };

  let liveAnnouncer: {
    announce: ReturnType<typeof vi.fn>;
  };

  const mockBlocks = [createBlock(), createBlock({ side: 'Back' })];

  async function setup() {
    cardService = createMockCardService([], [], {
      getBlocks: vi.fn((cardId: string) => mockBlocks.filter((block) => block.cardId === cardId)),
    });
    dbService = createMockDbService();
    deckService = createMockDeckService();
    deckCardService = createMockDeckCardService();

    dialog = {
      open: vi.fn(),
    };

    liveAnnouncer = {
      announce: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [CardManagement],
      providers: [
        { provide: CardService, useValue: cardService },
        { provide: DbService, useValue: dbService },
        { provide: LiveAnnouncer, useValue: liveAnnouncer },
        { provide: DeckService, useValue: deckService },
        { provide: DeckCardService, useValue: deckCardService },
      ],
    })
      .overrideProvider(MatDialog, { useValue: dialog })
      .compileComponents();

    fixture = TestBed.createComponent(CardManagement);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  describe('CardManagement component logic', () => {
    beforeEach(async () => {
      await setup();
    });

    it('creates', () => {
      expect(component).toBeTruthy();
    });

    it('loads non-deleted cards into the table', () => {
      const activeCard = createCard({ id: 'card-1', name: 'Active Card' });
      const deletedCard = createCard({
        id: 'card-2',
        name: 'Deleted Card',
        deletedAt: new Date(),
      });

      cardService.getBlocks.mockReturnValue([]);

      cardService.cardsSubject.next([activeCard, deletedCard]);

      expect(component.dataSource.data.length).toBe(1);
      expect(component.dataSource.data[0].card).toEqual(activeCard);
    });

    it('loads cards in ascending creation date order', () => {
      const olderCard = createCard({
        id: 'card-1',
        createdAt: new Date('2026-01-01'),
      });

      const newerCard = createCard({
        id: 'card-2',
        createdAt: new Date('2026-02-01'),
      });

      cardService.cardsSubject.next([newerCard, olderCard]);

      expect(component.dataSource.data.map((row) => row.card)).toEqual([olderCard, newerCard]);
    });

    it('sorts blocks with Front before Back', () => {
      const card = createCard({ id: 'card-1' });

      const backBlock = createBlock({
        cardId: card.id,
        side: 'Back',
        textValue: 'Back',
      });

      const frontBlock = createBlock({
        cardId: card.id,
        side: 'Front',
        textValue: 'Front',
      });

      cardService.getBlocks.mockReturnValue([backBlock, frontBlock]);

      cardService.cardsSubject.next([card]);

      expect(component.dataSource.data[0].blocks).toEqual([frontBlock, backBlock]);
    });

    it('populates deck assignments for each card', () => {
      const card1 = createCard({ id: 'card-1' });
      const card2 = createCard({ id: 'card-2' });

      cardService.decksAssignedToCard.mockImplementation((cardId: string) => {
        return cardId === card1.id ? ['TypeScript', 'JavaScript'] : [];
      });

      cardService.cardsSubject.next([card1, card2]);

      expect(
        component.dataSource.data.find((row) => row.card.id === card1.id)?.decksAssigned,
      ).toEqual(['TypeScript', 'JavaScript']);

      expect(
        component.dataSource.data.find((row) => row.card.id === card2.id)?.decksAssigned,
      ).toEqual([]);
    });

    it('updates displayed deck names when deck state changes', () => {
      const card = createCard();
      const deck = createDeck({ name: 'Original Name' });

      cardService.decksAssignedToCard.mockReturnValue(['Original Name']);

      deckService.decksSubject.next([deck]);
      cardService.cardsSubject.next([card]);

      expect(component.dataSource.data[0].decksAssigned).toEqual(['Original Name']);

      cardService.decksAssignedToCard.mockReturnValue(['Updated Name']);

      deckService.decksSubject.next([{ ...deck, name: 'Updated Name' }]);

      expect(component.dataSource.data[0].decksAssigned).toEqual(['Updated Name']);
    });

    it('updates displayed assignments when deck-card state changes', () => {
      const card = createCard();
      const deckCard = createDeckCard({ cardId: card.id });

      cardService.decksAssignedToCard.mockReturnValue([]);
      cardService.cardsSubject.next([card]);

      expect(component.dataSource.data[0].decksAssigned).toEqual([]);

      cardService.decksAssignedToCard.mockReturnValue(['Biology']);
      deckCardService.deckCardsSubject.next([deckCard]);

      expect(component.dataSource.data[0].decksAssigned).toEqual(['Biology']);

      cardService.decksAssignedToCard.mockReturnValue([]);
      deckCardService.deckCardsSubject.next([]);

      expect(component.dataSource.data[0].decksAssigned).toEqual([]);
    });

    it('sets paginator and sort after view init', () => {
      component.ngAfterViewInit();

      expect(component.dataSource.paginator).toBe(component.paginator);
      expect(component.dataSource.sort).toBe(component.sort);
    });

    it('filterPredicate matches card name', () => {
      component.ngAfterViewInit();

      const row = createCardRow({ card: createCard({ name: 'Biology Card' }) });

      expect(component.dataSource.filterPredicate(row, 'biology')).toBe(true);
    });

    it('filterPredicate matches block text', () => {
      component.ngAfterViewInit();

      const row = createCardRow({
        blocks: [
          createBlock(),
          createBlock({
            textValue: 'Mitochondria is the powerhouse',
          }),
        ],
      });

      expect(component.dataSource.filterPredicate(row, 'powerhouse')).toBe(true);
    });

    it('filterPredicate matches any assigned deck name regardless of case', () => {
      const row = createCardRow({
        decksAssigned: ['JavaScript', 'TypeScript Testing'],
      });

      expect(component.dataSource.filterPredicate(row, '  TYPESCRIPT  ')).toBe(true);
    });

    it('filterPredicate returns false when no match exists', () => {
      component.ngAfterViewInit();

      const row = createCardRow({
        blocks: [
          createBlock({
            textValue: 'Cell membrane',
          }),
        ],
      });

      expect(component.dataSource.filterPredicate(row, 'history')).toBe(false);
    });

    it('applies filter and resets paginator to first page', () => {
      const firstPageSpy = vi.spyOn(component.paginator, 'firstPage');

      component.applyFilter({
        target: { value: ' Biology ' },
      } as unknown as Event);

      expect(component.dataSource.filter).toBe('biology');
      expect(firstPageSpy).toHaveBeenCalledOnce();
    });

    it('announces ascending sort', () => {
      component.announceSortChange({
        active: 'name',
        direction: 'asc',
      });

      expect(liveAnnouncer.announce).toHaveBeenCalledWith('Sorted ascending');
    });

    it('announces descending sort', () => {
      component.announceSortChange({
        active: 'name',
        direction: 'desc',
      });

      expect(liveAnnouncer.announce).toHaveBeenCalledWith('Sorted descending');
    });

    it('announces sorting cleared', () => {
      component.announceSortChange({
        active: 'name',
        direction: '',
      });

      expect(liveAnnouncer.announce).toHaveBeenCalledWith('Sorting cleared');
    });

    it('returns the creation timestamp for the added column', () => {
      const createdAt = new Date('2026-01-01T12:00:00Z');
      const row = createCardRow({
        card: createCard({ createdAt }),
      });

      expect(component.dataSource.sortingDataAccessor(row, 'added')).toBe(createdAt.getTime());
    });

    it('returns the lowercase card name for the name column', () => {
      const row = createCardRow({
        card: createCard({ name: 'TypeScript Testing' }),
      });

      expect(component.dataSource.sortingDataAccessor(row, 'name')).toBe('typescript testing');
    });

    it('returns 1 when the card is assigned to a deck', () => {
      const row = createCardRow({
        decksAssigned: ['TypeScript'],
      });

      expect(component.dataSource.sortingDataAccessor(row, 'decks')).toBe(1);
    });

    it('returns -1 when the card is not assigned to a deck', () => {
      const row = createCardRow({
        decksAssigned: [],
      });

      expect(component.dataSource.sortingDataAccessor(row, 'decks')).toBe(-1);
    });

    it('returns an empty string for an unsupported column', () => {
      const row = createCardRow();

      expect(component.dataSource.sortingDataAccessor(row, 'unknown')).toBe('');
    });

    it('detects when all rows are selected', () => {
      const row1 = { card: createCard({ name: 'One' }), blocks: [], decksAssigned: [] };
      const row2 = { card: createCard({ name: 'Two' }), blocks: [], decksAssigned: [] };

      component.dataSource.data = [row1, row2];

      component.selection.select(row1, row2);

      expect(component.isAllSelected()).toBe(true);
    });

    it('selects all rows when not all are selected', () => {
      const row1 = { card: createCard({ name: 'One' }), blocks: [], decksAssigned: [] };
      const row2 = { card: createCard({ name: 'Two' }), blocks: [], decksAssigned: [] };

      component.dataSource.data = [row1, row2];

      component.toggleAllRows();

      expect(component.selection.selected).toEqual([row1, row2]);
    });

    it('clears selection when all rows are selected', () => {
      const row1 = { card: createCard({ name: 'One' }), blocks: [], decksAssigned: [] };
      const row2 = { card: createCard({ name: 'Two' }), blocks: [], decksAssigned: [] };

      component.dataSource.data = [row1, row2];
      component.selection.select(row1, row2);

      component.toggleAllRows();

      expect(component.selection.selected).toEqual([]);
    });

    it('returns checkbox label for deselecting all', () => {
      const row = { card: createCard({ name: 'One' }), blocks: [], decksAssigned: [] };

      component.dataSource.data = [row];
      component.selection.select(row);

      expect(component.checkboxLabel()).toBe('deselect all');
    });

    it('returns checkbox label for a selected row', () => {
      const row = createCardRow({ card: createCard({ name: 'Card One' }) });

      component.selection.select(row);

      expect(component.checkboxLabel(row)).toBe('deselect row Card One');
    });

    it('returns checkbox label for an unselected row', () => {
      const row = createCardRow({ card: createCard({ name: 'Card One' }) });

      expect(component.checkboxLabel(row)).toBe('select row Card One');
    });

    it('toggles expanded card', () => {
      const row = createCardRow();

      component.toggle(row);

      expect(component.expandedCard).toBe(row);
      expect(component.isExpanded(row)).toBe(true);

      component.toggle(row);

      expect(component.expandedCard).toBeNull();
    });

    it('opens add dialog and adds card when dialog returns a result', () => {
      const request = createCardRequest();
      const dialogRef = createDialogRef(request);

      dialog.open.mockReturnValue(dialogRef);

      component.addCard();

      expect(dialog.open).toHaveBeenCalledWith(AddEditCardDialog);
      expect(cardService.add).toHaveBeenCalledWith(request);
    });

    it('does not add card when add dialog is cancelled', () => {
      const dialogRef = createDialogRef(undefined);

      dialog.open.mockReturnValue(dialogRef);

      component.addCard();

      expect(cardService.add).not.toHaveBeenCalled();
    });

    it('opens edit dialog with card and blocks, then edits when dialog returns a result', () => {
      const card = createCard();
      const blocks = [createBlock({ cardId: card.id })];
      const request = createCardRequest();

      const dialogRef = createDialogRef(request);

      dialog.open.mockReturnValue(dialogRef);

      component.editCard(card, blocks);

      expect(dialog.open).toHaveBeenCalledWith(AddEditCardDialog, {
        data: { card, blocks },
      });

      expect(cardService.edit).toHaveBeenCalledWith(request);
    });

    it('does not edit when edit dialog is cancelled', () => {
      const card = createCard();
      const blocks = [createBlock({ cardId: card.id })];

      const dialogRef = createDialogRef(null);

      dialog.open.mockReturnValue(dialogRef);

      component.editCard(card, blocks);

      expect(cardService.edit).not.toHaveBeenCalled();
    });

    it('does not open remove warning when selection is empty', () => {
      component.removeWarning();

      expect(dialog.open).not.toHaveBeenCalled();
    });

    it('opens warning dialog and deletes selected cards when confirmed', () => {
      const row = createCardRow();

      component.selection.select(row);

      const dialogRef = createDialogRef(true);
      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning();

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question: 'Are you sure you want to delete the card(s)?',
          title: 'Delete Card(s)',
        },
      });

      expect(cardService.delete).toHaveBeenCalledWith([row.card]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('does not delete selected cards when warning dialog is cancelled', () => {
      const row = createCardRow();

      component.selection.select(row);

      const dialogRef = createDialogRef(false);
      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning();

      expect(cardService.delete).not.toHaveBeenCalled();
      expect(component.selection.isEmpty()).toBe(false);
    });

    it('removeCards deletes selected cards and clears selection', () => {
      const row = createCardRow();

      component.selection.select(row);

      component.removeCards().subscribe();

      expect(cardService.delete).toHaveBeenCalledWith([row.card]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('closes open dialog on destroy', () => {
      const close = vi.fn();

      const dialogRef = {
        afterClosed: vi.fn(() => new Subject().asObservable()),
        close,
      };

      dialog.open.mockReturnValue(dialogRef);

      component.addCard();
      component.ngOnDestroy();

      expect(close).toHaveBeenCalledOnce();
    });
  });
  describe('CardManagement UI logic', () => {
    let loader: HarnessLoader;
    const card1 = createCard({
      id: 'card-1',
      name: 'Biology',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
    });

    const card2 = createCard({
      id: 'card-2',
      name: 'Chemistry',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
    });

    beforeEach(async () => {
      loader = await setup();

      cardService.cardsSubject.next([card1, card2]);

      fixture.detectChanges();
      await fixture.whenStable();
    });

    it('filters cards from the input', async () => {
      const firstPageSpy = vi.spyOn(component.paginator, 'firstPage');

      const input = await loader.getHarness(MatInputHarness.with({ placeholder: 'Filter Cards' }));

      await input.setValue('biology');

      fixture.detectChanges();
      await fixture.whenStable();

      expect(component.dataSource.filter).toBe('biology');
      expect(firstPageSpy).toHaveBeenCalled();
    });

    it('opens add dialog when Add button is clicked', async () => {
      const cardRequest = createCardRequest();

      dialog.open.mockReturnValue(createDialogRef(cardRequest));

      const addButton = await loader.getHarness(MatButtonHarness.with({ text: 'Add' }));

      await addButton.click();

      expect(dialog.open).toHaveBeenCalledWith(AddEditCardDialog);
      expect(cardService.add).toHaveBeenCalledWith(cardRequest);
    });

    it('keeps Delete button disabled when no rows are selected', async () => {
      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));

      expect(await deleteButton.isDisabled()).toBe(true);
    });

    it('enables Delete button after selecting a row', async () => {
      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);

      await checkboxes[1].check();

      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));

      expect(await deleteButton.isDisabled()).toBe(false);
    });

    it('opens warning dialog and deletes selected card when confirmed', async () => {
      dialog.open.mockReturnValue(createDialogRef(true));

      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);
      await checkboxes[1].check();

      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));
      await deleteButton.click();

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question: 'Are you sure you want to delete the card(s)?',
          title: 'Delete Card(s)',
        },
      });

      expect(cardService.delete).toHaveBeenCalledWith([card1]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('does not delete selected card when warning dialog is cancelled', async () => {
      dialog.open.mockReturnValue(createDialogRef(false));

      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);
      await checkboxes[1].check();

      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));
      await deleteButton.click();

      expect(cardService.delete).not.toHaveBeenCalled();
      expect(component.selection.isEmpty()).toBe(false);
    });

    it('does not add card when add dialog is cancelled', async () => {
      dialog.open.mockReturnValue(createDialogRef(undefined));

      const addButton = await loader.getHarness(MatButtonHarness.with({ text: 'Add' }));
      await addButton.click();

      expect(cardService.add).not.toHaveBeenCalled();
    });

    it('opens edit dialog when Edit button is clicked', async () => {
      const cardRequest = createCardRequest();

      dialog.open.mockReturnValue(createDialogRef(cardRequest));

      const editButtons = await loader.getAllHarnesses(MatButtonHarness.with({ text: 'Edit' }));

      await editButtons[0].click();

      expect(dialog.open).toHaveBeenCalledWith(AddEditCardDialog, {
        data: {
          card: card1,
          blocks: expect.any(Array),
        },
      });

      expect(cardService.edit).toHaveBeenCalledWith(cardRequest);
    });

    it('expands a card row when expand button is clicked', async () => {
      expect(component.expandedCard).toBeNull();

      const expandButton = await loader.getHarness(
        MatButtonHarness.with({ selector: '.card-toggle-button' }),
      );

      await expandButton.click();

      expect(component.expandedCard?.card).toEqual(card1);
    });

    it('toggles all rows from the header checkbox', async () => {
      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);

      await checkboxes[0].check();

      expect(component.selection.selected.length).toBe(2);

      await checkboxes[0].uncheck();

      expect(component.selection.selected.length).toBe(0);
    });

    it('announces sort changes when Card header is clicked', async () => {
      const sortHeader = await loader.getHarness(
        MatSortHeaderHarness.with({ selector: '.card-header-cell' }),
      );

      await sortHeader.click();

      expect(liveAnnouncer.announce).toHaveBeenCalledWith('Sorted ascending');
    });
  });
});
