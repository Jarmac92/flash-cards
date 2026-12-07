import { Component, computed, DestroyRef, inject, ViewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSort, MatSortModule, Sort } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { DeckService } from '../../features/decks/services/deck.service';
import { Deck, DeckType, DeckTypeLabels } from '../../features/decks/models';
import { SelectionModel } from '@angular/cdk/collections';
import { LiveAnnouncer } from '@angular/cdk/a11y';
import { filter, finalize, map, Observable, switchMap, tap } from 'rxjs';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { AddEditDeckDialog } from '../../features/decks/dialogs/add-edit-deck-dialog/add-edit-deck-dialog';
import { DeckRequest } from '../../features/decks/api/deck-request.model';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { ToastService } from '../../core/services/toast.service';
import { BreakpointObserver } from '@angular/cdk/layout';
@Component({
  selector: 'app-deck-management',
  imports: [
    MatFormFieldModule,
    MatInputModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatIconModule,
    MatCheckboxModule,
    MatDialogModule,
    DatePipe
  ],
  templateUrl: './deck-management.html',
  styleUrl: './deck-management.scss',
})
export class DeckManagement {
  private readonly deckService = inject(DeckService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private liveAnnouncer = inject(LiveAnnouncer);
  private dialog = inject(MatDialog);
  private dialogRef: MatDialogRef<AddEditDeckDialog> | MatDialogRef<WarningDialog> | null = null;
  private readonly breakpointObserver = inject(BreakpointObserver);

  dataSource = new MatTableDataSource<Deck>();
  selection = new SelectionModel<Deck>(true, []);

  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  readonly deckTypeLabels = DeckTypeLabels;

  readonly isMobile = toSignal(
    this.breakpointObserver.observe('(max-width: 600px').pipe(
      map(result => result.matches)
    ),
    { initialValue: false }
  )

  readonly displayedColumns = computed(() => 
    this.isMobile() 
      ? ['select','name', 'buttons']
      : ['select', 'added', 'name', 'description', 'type', 'buttons']
  )

  ngOnInit(): void {
    this.deckService.decks$
      .pipe(
        map((decks) =>
          decks
            .filter((deck) => !deck.deletedAt)
            .sort((a,b) => a.createdAt.getTime() - b.createdAt.getTime())
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((decks) => {
        this.dataSource.data = decks;
      });
  }

  ngAfterViewInit(): void {
    this.dataSource.sortingDataAccessor = (row: Deck, column: string) => {
      switch(column) {
        case 'name':
          return row.name.toLowerCase();
        case 'description':
          return row.description?.toLowerCase() || '\uFFFF';
        case 'added':
          return row.createdAt.getTime();
        case 'type':
          return row.type;
        default:
          return '';
      }
    }

    this.dataSource.filterPredicate = (row: Deck, filter: string): boolean => {
      filter = filter.trim().toLowerCase();

      if (row.name.toLowerCase().includes(filter)) {
        return true;
      }

      if (row.description?.toLowerCase().includes(filter)) {
        return true;
      }

      if (row.type.toLowerCase().includes(filter)) {
        return true;
      }

      return false;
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

  checkboxLabel(row?: Deck): string {
    if (!row) {
      return `${this.isAllSelected() ? 'deselect' : 'select'} all`;
    }
    return `${this.selection.isSelected(row) ? 'deselect' : 'select'} row ${row.name}`;
  }

  getDeckTypeLabel(type: DeckType | null | undefined): string {
    return type ? this.deckTypeLabels[type] : '';
  }

  addDeck(): void {
    this.dialogRef = this.dialog.open(AddEditDeckDialog);

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is DeckRequest => !!result),
        switchMap((result) => this.deckService.add(result).pipe(
          tap(() => this.toast.success('Deck added successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  editDeck(deck: Deck): void {
    this.dialogRef = this.dialog.open(AddEditDeckDialog, {
      data: { deck: deck },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is DeckRequest => !!result),
        switchMap((result) => this.deckService.edit(result).pipe(
          tap(() => this.toast.success('Deck edited successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  removeWarning(): void {
    if (this.selection.isEmpty()) return;

    this.dialogRef = this.dialog.open(WarningDialog, {
      data: {
        question: 'Are you sure you want to delete the deck(s)?',
        title: 'Delete Deck(s)',
      },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.removeDecks().pipe(
          tap(() => this.toast.success('Deck(s) removed successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  removeDecks(): Observable<void> {
    const decks = this.selection.selected;

    return this.deckService.delete(decks).pipe(tap(() => this.selection.clear()));
  }
}
