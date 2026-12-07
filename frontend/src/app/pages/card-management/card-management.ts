import { Component, computed, DestroyRef, inject, ViewChild } from '@angular/core';
import { CardService } from '../../features/cards/services/card.service';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatSort, MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { DisplayCard } from '../../features/cards/display';
import { combineLatest, filter, finalize, map, Observable, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { LiveAnnouncer } from '@angular/cdk/a11y';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { SelectionModel } from '@angular/cdk/collections';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { AddEditCardDialog } from '../../features/cards/dialogs/add-edit-card-dialog/add-edit-card-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { CardBlock, FlashCard } from '../../features/cards/models';
import { CardRequest } from '../../features/cards/api';
import { DatePipe } from '@angular/common';
import { MatMenuModule } from '@angular/material/menu';
import { MatListModule } from '@angular/material/list';
import { DeckService } from '../../features/decks/services/deck.service';
import { DeckCardService } from '../../features/deck-cards/services/deck-card.service';
import { ToastService } from '../../core/services/toast.service';
import { BreakpointObserver } from '@angular/cdk/layout';

@Component({
  selector: 'app-card-management',
  imports: [
    MatFormFieldModule,
    MatInputModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatIconModule,
    MatCheckboxModule,
    MatCardModule,
    MatDialogModule,
    MatMenuModule,
    MatListModule,
    DatePipe,
  ],
  templateUrl: './card-management.html',
  styleUrl: './card-management.scss',
})
export class CardManagement {
  private readonly cardService = inject(CardService);
  private readonly deckService = inject(DeckService);
  private readonly deckCardService = inject(DeckCardService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private liveAnnouncer = inject(LiveAnnouncer);
  private dialog = inject(MatDialog);
  private dialogRef: MatDialogRef<AddEditCardDialog> | MatDialogRef<WarningDialog> | null = null;
  private readonly breakpointObserver = inject(BreakpointObserver);

  dataSource = new MatTableDataSource<DisplayCard>();
  
  selection = new SelectionModel<DisplayCard>(true, []);
  expandedCard: DisplayCard | null = null;

  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  readonly isMobile = toSignal(
    this.breakpointObserver.observe('(max-width: 600px').pipe(
      map(result => result.matches)
    ),
    { initialValue: false }
  )

  readonly displayedColumns = computed(() => 
    this.isMobile() 
      ? ['select', 'name', 'expand', 'buttons']
      : ['select', 'added', 'name', 'expand', 'decks', 'buttons']
  )

  ngOnInit(): void {
    combineLatest([
      this.cardService.cardStates$,
      this.deckService.decks$,
      this.deckCardService.deckCards$,
    ])
      .pipe(
        map(([[cards]]) =>
          cards
            .filter((card) => !card.deletedAt)
            .sort((a, b) => a.createdAt.getTime() - b.createdAt.getTime())
            .map((card) => ({
              card,
              blocks: [...this.cardService.getBlocks(card.id)].sort((a, b) => {
                if (a.side === b.side) return 0;
                return a.side === 'Front' ? -1 : 1;
              }),
              decksAssigned: this.cardService.decksAssignedToCard(card.id),
            })),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((displayCards) => {
        this.dataSource.data = displayCards;
      });
  }

  ngAfterViewInit(): void {
    this.dataSource.sortingDataAccessor = (row: DisplayCard, column: string) => {
      switch (column) {
        case 'added':
          return row.card.createdAt.getTime();
        case 'name':
          return row.card.name.toLowerCase();
        case 'decks':
          return row.decksAssigned.length ? 1 : -1;
        default:
          return '';
      }
    };

    this.dataSource.filterPredicate = (row: DisplayCard, filter: string): boolean => {
      filter = filter.trim().toLowerCase();

      if (row.card.name.toLowerCase().includes(filter)) {
        return true;
      }

      if (row.decksAssigned.some((str) => str.toLowerCase().includes(filter))) {
        return true;
      }

      return row.blocks.some((block) => block.textValue?.toLowerCase().includes(filter));
    };

    this.dataSource.paginator = this.paginator;
    this.dataSource.sort = this.sort;
  }

  ngOnDestroy(): void {
    this.dialogRef?.close();
  }

  applyFilter(event: Event): void {
    const filterValue = (event.target as HTMLInputElement).value;
    this.dataSource.filter = filterValue.trim().toLowerCase();

    if (this.dataSource.paginator) {
      this.dataSource.paginator.firstPage();
    }
  }

  announceSortChange(sortState: Sort): void {
    if (sortState.direction) {
      this.liveAnnouncer.announce(`Sorted ${sortState.direction}ending`);
    } else {
      this.liveAnnouncer.announce('Sorting cleared');
    }
  }

  isAllSelected(): boolean {
    const numSelected = this.selection.selected.length;
    const numRows = this.dataSource.data.length;
    return numSelected === numRows;
  }

  toggleAllRows(): void {
    if (this.isAllSelected()) {
      this.selection.clear();
      return;
    }

    this.selection.select(...this.dataSource.data);
  }

  checkboxLabel(row?: DisplayCard): string {
    if (!row) {
      return `${this.isAllSelected() ? 'deselect' : 'select'} all`;
    }
    return `${this.selection.isSelected(row) ? 'deselect' : 'select'} row ${row.card.name}`;
  }

  isExpanded(card: DisplayCard): boolean {
    return this.expandedCard === card;
  }

  toggle(card: DisplayCard): void {
    this.expandedCard = this.isExpanded(card) ? null : card;
  }

  addCard(): void {
    this.dialogRef = this.dialog.open(AddEditCardDialog);

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is CardRequest => !!result),
        switchMap((result) => this.cardService.add(result).pipe(
          tap(() => this.toast.success('Card added successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  editCard(card: FlashCard, blocks: CardBlock[]): void {
    this.dialogRef = this.dialog.open(AddEditCardDialog, {
      data: { card, blocks },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is CardRequest => !!result),
        switchMap((result) => this.cardService.edit(result).pipe(
          tap(() => this.toast.success('Card edited successfully'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  removeWarning(): void {
    if (this.selection.isEmpty()) return;

    this.dialogRef = this.dialog.open(WarningDialog, {
      data: {
        question: 'Are you sure you want to delete the card(s)?',
        title: 'Delete Card(s)',
      },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.removeCards().pipe(
          tap(() => this.toast.success('Card(s) removed successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  removeCards(): Observable<void> {
    const cards = this.selection.selected.map((dc) => dc.card);

    return this.cardService.delete(cards).pipe(tap(() => this.selection.clear()));
  }
}
