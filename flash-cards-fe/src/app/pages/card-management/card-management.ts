import { Component, DestroyRef, inject, ViewChild } from '@angular/core';
import { CardService } from '../../features/cards/services/card.service';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatSort, MatSortModule, Sort } from '@angular/material/sort';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { DisplayCard } from '../../features/cards/display';
import { filter, finalize, map, Observable, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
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
  ],
  templateUrl: './card-management.html',
  styleUrl: './card-management.scss',
})
export class CardManagement {
  private readonly cardService = inject(CardService);
  private readonly destroyRef = inject(DestroyRef);
  private liveAnnouncer = inject(LiveAnnouncer);
  private dialog = inject(MatDialog);
  private dialogRef: MatDialogRef<AddEditCardDialog> | MatDialogRef<WarningDialog> | null = null;

  dataSource = new MatTableDataSource<DisplayCard>();
  displayedColumns: string[] = ['select', 'name', 'expand', 'buttons'];
  selection = new SelectionModel<DisplayCard>(true, []);
  expandedCard: DisplayCard | null = null;

  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  ngOnInit(): void {
    this.cardService.cards$
      .pipe(
        map((cards) =>
          cards
            .filter((card) => !card.deletedAt)
            .map((card) => {
              const blocks = this.cardService.getBlocks(card.id);

              return {
                card: card,
                blocks: [...blocks].sort((a, b) => {
                  if (a.side === b.side) return 0;
                  return a.side === 'Front' ? -1 : 1;
                }),
              };
            }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((displayCards) => {
        this.dataSource.data = displayCards;
      });
  }

  ngAfterViewInit(): void {
    this.dataSource.paginator = this.paginator;
    this.dataSource.sort = this.sort;
    this.dataSource.filterPredicate = (row: DisplayCard, filter: string): boolean => {
      filter = filter.trim().toLowerCase();

      if (row.card.name.toLowerCase().includes(filter)) {
        return true;
      }

      return row.blocks.some((block) => block.textValue?.toLowerCase().includes(filter));
    };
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
        switchMap((result) => this.cardService.add(result)),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  editCard(card: FlashCard, blocks: CardBlock[]) : void {
    this.dialogRef = this.dialog.open(AddEditCardDialog, {
      data: { card, blocks },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is CardRequest => !!result),
        switchMap((result) => this.cardService.edit(result)),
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
        switchMap(() => this.removeCards()),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }

  removeCards(): Observable<void> {
    const cards = this.selection.selected.map((dc) => dc.card);

    return this.cardService.delete(cards).pipe(tap(() => this.selection.clear()));
  }
}
