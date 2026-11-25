import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DeckManagement } from './deck-management';
import { createMockDbService, createMockDeckService } from '../../../test/mocks';
import { DeckService } from '../../features/decks/services/deck.service';
import { DbService } from '../../core/services';
import { LiveAnnouncer } from '@angular/cdk/a11y';
import { MatDialog } from '@angular/material/dialog';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { createDeck, createDeckRequest } from '../../../test/factories';
import { createDialogRef } from '../../../test/components';
import { AddEditDeckDialog } from '../../features/decks/dialogs/add-edit-deck-dialog/add-edit-deck-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { Subject } from 'rxjs';
import { HarnessLoader } from '@angular/cdk/testing';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatCheckboxHarness } from '@angular/material/checkbox/testing';
import { MatSortHeaderHarness } from '@angular/material/sort/testing';

describe('DeckManagement', () => {
  let component: DeckManagement;
  let fixture: ComponentFixture<DeckManagement>;
  let dbService: ReturnType<typeof createMockDbService>;
  let deckService: ReturnType<typeof createMockDeckService>;

  let dialog: {
    open: ReturnType<typeof vi.fn>;
  };

  let liveAnnouncer: {
    announce: ReturnType<typeof vi.fn>;
  };

  async function setup() {
    deckService = createMockDeckService([]);
    dbService = createMockDbService();

    dialog = {
      open: vi.fn(),
    };

    liveAnnouncer = {
      announce: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [DeckManagement],
      providers: [
        { provide: DeckService, useValue: deckService },
        { provide: DbService, useValue: dbService },
        { provide: LiveAnnouncer, useValue: liveAnnouncer },
      ],
    })
      .overrideProvider(MatDialog, { useValue: dialog })
      .compileComponents();

    fixture = TestBed.createComponent(DeckManagement);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  describe('Deck Management Logic', () => {
    beforeEach(async () => {
      await setup();
    });

    it('creates', () => {
      expect(component).toBeTruthy();
    });

    it('loads non-deleted decks into the table', () => {
      const activeDeck = createDeck({ id: 'deck-1', name: 'Active Deck' });
      const deletedDeck = createDeck({
        id: 'deck-2',
        name: 'Deleted Deck',
        deletedAt: new Date(),
      });

      deckService.decksSubject.next([activeDeck, deletedDeck]);

      expect(component.dataSource.data.length).toBe(1);
      expect(component.dataSource.data[0]).toEqual(activeDeck);
    });

    it('loads decks in ascending creation date order', () => {
      const olderDeck = createDeck({
        createdAt: new Date('2026-01-01'),
      });

      const newerDeck = createDeck({
        createdAt: new Date('2026-02-01'),
      });

      deckService.decksSubject.next([newerDeck, olderDeck]);

      expect(component.dataSource.data[0]).toEqual(olderDeck);
      expect(component.dataSource.data[1]).toEqual(newerDeck);
    });

    it('sorts decks with deck lists before decks', () => {
      const deckList = createDeck({ id: 'deck-1', type: 'DeckList' });
      const deck1 = createDeck({ id: 'deck-2', type: 'Deck' });
      const deck2 = createDeck({ id: 'deck-3', type: 'Deck' });

      deckService.decksSubject.next([deck1, deckList, deck2]);

      expect(component.dataSource.data[0]).toEqual(deckList);
      expect(component.dataSource.data[1]).toEqual(deck1);
      expect(component.dataSource.data[2]).toEqual(deck2);
    });

    it('sets paginator and sort after view init', () => {
      component.ngAfterViewInit();

      expect(component.dataSource.paginator).toBe(component.paginator);
      expect(component.dataSource.sort).toBe(component.sort);
    });

    it('filterPredicate matches deck name', () => {
      component.ngAfterViewInit();

      const row = createDeck({ name: 'Physics' });

      expect(component.dataSource.filterPredicate(row, 'Physics')).toBe(true);
    });

    it('filterPredicate matches description text', () => {
      component.ngAfterViewInit();

      const row = createDeck({ description: 'I need to pass this class' });

      expect(component.dataSource.filterPredicate(row, 'pass')).toBe(true);
    });

    it('filterPredicate returns false when no match exists', () => {
      component.ngAfterViewInit();

      const row = createDeck({ name: 'Biology' });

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

    it('returns the lowercase deck name for the name column', () => {
      const row = createDeck({ name: 'Typescript Testing' });

      expect(component.dataSource.sortingDataAccessor(row, 'name')).toBe('typescript testing');
    });

    it('returns the lowercase description name for the description column', () => {
      const row = createDeck({ description: 'This is for TeSting' });

      expect(component.dataSource.sortingDataAccessor(row, 'description')).toBe(
        'this is for testing',
      );
    });

    it('returns the sentinel for the description column when description is null', () => {
      const row = createDeck({ description: null });

      expect(component.dataSource.sortingDataAccessor(row, 'description')).toBe('\uFFFF');
    });

    it('returns the creation timestamp for the added column', () => {
      const createdAt = new Date('2026-01-01T12:00:00Z');
      const row = createDeck({ createdAt: createdAt });

      expect(component.dataSource.sortingDataAccessor(row, 'added')).toBe(createdAt.getTime());
    });

    it('returns an empty string for an unsupported column', () => {
      const row = createDeck();

      expect(component.dataSource.sortingDataAccessor(row, 'unknown')).toBe('');
    });

    it('detects when all rows are selected', () => {
      const row1 = createDeck();
      const row2 = createDeck();

      component.dataSource.data = [row1, row2];

      component.selection.select(row1, row2);

      expect(component.isAllSelected()).toBe(true);
    });

    it('selects all rows when not all are selected', () => {
      const row1 = createDeck();
      const row2 = createDeck();

      component.dataSource.data = [row1, row2];

      component.toggleAllRows();

      expect(component.selection.selected).toEqual([row1, row2]);
    });

    it('clears selection when all rows are selected', () => {
      const row1 = createDeck();
      const row2 = createDeck();

      component.dataSource.data = [row1, row2];
      component.selection.select(row1, row2);

      component.toggleAllRows();

      expect(component.selection.selected).toEqual([]);
    });

    it('returns checkbox label for deselecting all', () => {
      const row = createDeck();

      component.dataSource.data = [row];
      component.selection.select(row);

      expect(component.checkboxLabel()).toBe('deselect all');
    });

    it('returns checkbox label for a selected row', () => {
      const row = createDeck({ name: 'Deck One' });

      component.selection.select(row);

      expect(component.checkboxLabel(row)).toBe('deselect row Deck One');
    });

    it('returns checkbox label for an unselected row', () => {
      const row = createDeck({ name: 'Deck One' });

      expect(component.checkboxLabel(row)).toBe('select row Deck One');
    });

    it('opens add dialog and adds deck when dialog returns a result', () => {
      const request = createDeckRequest();
      const dialogRef = createDialogRef(request);

      dialog.open.mockReturnValue(dialogRef);

      component.addDeck();

      expect(dialog.open).toHaveBeenCalledWith(AddEditDeckDialog);
      expect(deckService.add).toHaveBeenCalledWith(request);
    });

    it('does not add deck when add dialog is cancelled', () => {
      const dialogRef = createDialogRef(undefined);

      dialog.open.mockReturnValue(dialogRef);

      component.addDeck();

      expect(deckService.add).not.toHaveBeenCalled();
    });

    it('opens edit dialog with deck, then edits when dialog returns a result', () => {
      const deck = createDeck();
      const request = createDeckRequest();

      const dialogRef = createDialogRef(request);

      dialog.open.mockReturnValue(dialogRef);

      component.editDeck(deck);

      expect(dialog.open).toHaveBeenCalledWith(AddEditDeckDialog, {
        data: { deck },
      });

      expect(deckService.edit).toHaveBeenCalledWith(request);
    });

    it('does not edit when edit dialog is cancelled', () => {
      const deck = createDeck();

      const dialogRef = createDialogRef(null);

      dialog.open.mockReturnValue(dialogRef);

      component.editDeck(deck);

      expect(deckService.edit).not.toHaveBeenCalled();
    });

    it('does not open remove warning when selection is empty', () => {
      component.removeWarning();

      expect(dialog.open).not.toHaveBeenCalled();
    });

    it('opens warning dialog and deletes selected decks when confirmed', () => {
      const row = createDeck();

      component.selection.select(row);

      const dialogRef = createDialogRef(true);
      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning();

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question: 'Are you sure you want to delete the deck(s)?',
          title: 'Delete Deck(s)',
        },
      });

      expect(deckService.delete).toHaveBeenCalledWith([row]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('does not delete selected cards when warning dialog is cancelled', () => {
      const row = createDeck();

      component.selection.select(row);

      const dialogRef = createDialogRef(false);
      dialog.open.mockReturnValue(dialogRef);

      component.removeWarning();

      expect(deckService.delete).not.toHaveBeenCalled();
      expect(component.selection.isEmpty()).toBe(false);
    });

    it('removeDecks deletes selected deckss and clears selection', () => {
      const row = createDeck();

      component.selection.select(row);

      component.removeDecks().subscribe();

      expect(deckService.delete).toHaveBeenCalledWith([row]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('closes open dialog on destroy', () => {
      const close = vi.fn();

      const dialogRef = {
        afterClosed: vi.fn(() => new Subject().asObservable()),
        close,
      };

      dialog.open.mockReturnValue(dialogRef);

      component.addDeck();
      component.ngOnDestroy();

      expect(close).toHaveBeenCalledOnce();
    });
  });

  describe('Deck Management UI logic', () => {
    let loader: HarnessLoader;
    const deck1 = createDeck({
      id: 'deck-1',
      name: 'Biology 101',
      description: 'Cells and Junk',
      type: 'Deck',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
    });

    const deck2 = createDeck({
      id: 'card-2',
      name: 'Organic Chem',
      description: 'Please pass',
      type: 'Deck',
      createdAt: new Date(),
      updatedAt: new Date(),
      deletedAt: null,
    });

    beforeEach(async () => {
      loader = await setup();

      deckService.decksSubject.next([deck1, deck2]);

      fixture.detectChanges();
      await fixture.whenStable();
    });

    it('filters decks from the input', async () => {
      const firstPageSpy = vi.spyOn(component.paginator, 'firstPage');

      const input = await loader.getHarness(MatInputHarness.with({ placeholder: 'Filter Decks' }));

      await input.setValue('biology');

      fixture.detectChanges();
      await fixture.whenStable();

      expect(component.dataSource.filter).toBe('biology');
      expect(firstPageSpy).toHaveBeenCalled();
    });

    it('opens add dialog when Add button is clicked', async () => {
      const deckRequest = createDeckRequest();

      dialog.open.mockReturnValue(createDialogRef(deckRequest));

      const addButton = await loader.getHarness(MatButtonHarness.with({ text: 'Add' }));

      await addButton.click();

      expect(dialog.open).toHaveBeenCalledWith(AddEditDeckDialog);
      expect(deckService.add).toHaveBeenCalledWith(deckRequest);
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

    it('opens warning dialog and deletes selected deck when confirmed', async () => {
      dialog.open.mockReturnValue(createDialogRef(true));

      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);
      await checkboxes[1].check();

      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));
      await deleteButton.click();

      expect(dialog.open).toHaveBeenCalledWith(WarningDialog, {
        data: {
          question: 'Are you sure you want to delete the deck(s)?',
          title: 'Delete Deck(s)',
        },
      });

      expect(deckService.delete).toHaveBeenCalledWith([deck1]);
      expect(component.selection.isEmpty()).toBe(true);
    });

    it('does not delete selected card when warning dialog is cancelled', async () => {
      dialog.open.mockReturnValue(createDialogRef(false));

      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);
      await checkboxes[1].check();

      const deleteButton = await loader.getHarness(MatButtonHarness.with({ text: 'Delete' }));
      await deleteButton.click();

      expect(deckService.delete).not.toHaveBeenCalled();
      expect(component.selection.isEmpty()).toBe(false);
    });

    it('does not add deck when add dialog is cancelled', async () => {
      dialog.open.mockReturnValue(createDialogRef(undefined));

      const addButton = await loader.getHarness(MatButtonHarness.with({ text: 'Add' }));
      await addButton.click();

      expect(deckService.add).not.toHaveBeenCalled();
    });

    it('opens edit dialog when Edit button is clicked', async () => {
      const deckRequest = createDeckRequest();

      dialog.open.mockReturnValue(createDialogRef(deckRequest));

      const editButtons = await loader.getAllHarnesses(MatButtonHarness.with({ text: 'Edit' }));

      await editButtons[0].click();

      expect(dialog.open).toHaveBeenCalledWith(AddEditDeckDialog, {
        data: {
          deck: deck1,
        },
      });

      expect(deckService.edit).toHaveBeenCalledWith(deckRequest);
    });

    it('toggles all rows from the header checkbox', async () => {
      const checkboxes = await loader.getAllHarnesses(MatCheckboxHarness);

      await checkboxes[0].check();

      expect(component.selection.selected.length).toBe(2);

      await checkboxes[0].uncheck();

      expect(component.selection.selected.length).toBe(0);
    });

    it('announces sort changes when deck header is clicked', async () => {
      const sortHeader = await loader.getHarness(
        MatSortHeaderHarness.with({ selector: '.deck-header-cell' }),
      );

      await sortHeader.click();

      expect(liveAnnouncer.announce).toHaveBeenCalledWith('Sorted ascending');
    });
  });
});
