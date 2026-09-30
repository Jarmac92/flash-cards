import { Component, DestroyRef, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { CardBlock, FlashCard } from '../../features/cards/models';
import { Deck } from '../../features/decks/models';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatExpansionModule } from '@angular/material/expansion';
import { DeckCard } from '../../features/deck-cards/models';
import { CardProgress, DeckContext, ReviewInterval } from '../../features/card-progress/models';
import { MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { CustomReviewDialog } from '../../shared/dialogs/custom-review-dialog/custom-review-dialog';
import { WarningDialog } from '../../shared/dialogs/warning-dialog/warning-dialog';
import { filter, finalize, map, Observable, of, switchMap, tap } from 'rxjs';
import { DeckService } from '../../features/decks/services/deck.service';
import { CardService } from '../../features/cards/services/card.service';
import { DeckCardService } from '../../features/deck-cards/services/deck-card.service';
import { DeckChildService } from '../../features/deck-children/services/deck-child.service';
import { CardProgressService } from '../../features/card-progress/services/card-progress.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ResetProgressRequest, ReviewProgressRequest } from '../../features/card-progress/api';
import { DeckRequest } from '../../features/decks/api/deck-request.model';

@Component({
  selector: 'app-study',
  imports: [
    MatButtonModule,
    MatSelectModule,
    MatIconModule,
    MatCardModule,
    MatToolbarModule,
    MatExpansionModule,
    MatDialogModule,
  ],
  templateUrl: './study.html',
  styleUrl: './study.scss',
})
export class Study {
  private dialog = inject(MatDialog);
  private dialogRef: MatDialogRef<CustomReviewDialog> | MatDialogRef<WarningDialog> | null = null;

  private readonly cardService = inject(CardService);
  private readonly deckService = inject(DeckService);
  private readonly deckCardService = inject(DeckCardService);
  private readonly deckChildService = inject(DeckChildService);
  private readonly progressService = inject(CardProgressService);
  private readonly destroyRef = inject(DestroyRef);

  decks: Deck[] = [];
  subDecks: Deck[] = [];
  cards: FlashCard[] = [];
  difficultySelect = ['Easy', 'Medium', 'Hard'] as const;

  selectedDeck: Deck | null = null;
  selectedSubDeck: Deck | null = null;

  selectedDeckCards: DeckCard[] = [];
  selectedDeckCard: DeckCard | null = null;

  selectedCard: FlashCard | null = null;
  selectedFront: CardBlock | null = null;
  selectedBack: CardBlock | null = null;

  selectedProgresses: CardProgress[] = [];
  selectedProgress: CardProgress | null = null;

  ngOnDestroy(): void {
    this.dialogRef?.close();
  }

  ngOnInit(): void {
    this.deckService.decks$
      .pipe(
        map((decks) =>
          decks
            .filter((deck) => !deck.deletedAt)
            .sort((a, b) => {
              if (a.type === b.type) return 0;
              return a.type === 'DeckList' ? -1 : 1;
            }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((decks) => {
        this.decks = decks;

        const selectedDeck = decks.find((x) => x.id === this.selectedDeck?.id) ?? decks[0] ?? null;

        this.changeDeck(selectedDeck);
      });
  }

  changeDeck(deck: Deck | null): void {
    this.selectedDeck = deck;

    if (!deck) {
      return;
    }

    if (deck.type === 'DeckList') {
      const previousSubDeckId = this.selectedSubDeck?.id;

      const deckChildren = this.deckChildService.getDeckChildrenByParent(deck.id);

      const deckIds = deckChildren.map((x) => x.childDeckId);

      this.subDecks = this.decks.filter((x) => deckIds.includes(x.id));

      this.selectedSubDeck =
        this.subDecks.find((x) => x.id === previousSubDeckId) ?? this.subDecks[0] ?? null;
      if (this.selectedSubDeck) {
        this.changeValues(this.selectedSubDeck.id, deck.id);
      } else {
        this.selectedProgresses = [];
        this.selectedDeckCards = [];
        this.selectedDeckCard = null;
        this.changeCardValues();
      }
      return;
    }

    this.subDecks = [];
    this.selectedSubDeck = null;
    this.changeValues(deck.id);
  }

  changeSubDeck(deck: Deck): void {
    this.selectedSubDeck = deck;

    if (this.selectedDeck) {
      this.changeValues(deck.id, this.selectedDeck.id);
    }
  }

  changeValues(deckId: string, deckListId: string = DeckContext.DeckOnly): void {
    this.selectedProgresses = this.progressService.getDeckProgress(deckId, deckListId) ?? [];

    const deckCards = this.deckCardService.getDeckCardsByDeck(deckId);
    const now = new Date();

    this.selectedDeckCards = deckCards.filter((deckCard) => {
      const progress = this.selectedProgresses.find((x) => x.cardId === deckCard.cardId);

      return !progress || this.isProgressDue(progress, now);
    });

    this.selectedDeckCard = this.selectedDeckCards[0] ?? null;
    this.changeCardValues();
  }

  private isProgressDue(progress: CardProgress, now: Date): boolean {
    return new Date(progress.nextReview) <= now;
  }

  changeCardValues(): void {
    const deckCard = this.selectedDeckCard;

    if (!deckCard) {
      this.selectedCard = null;
      this.selectedFront = null;
      this.selectedBack = null;
      this.selectedProgress = null;
      return;
    }

    this.selectedCard = this.cardService.getCard(deckCard.cardId) ?? null;

    const blocks = this.cardService.getBlocks(deckCard.cardId);

    this.selectedFront = blocks.find((x) => x.side === 'Front') ?? null;

    this.selectedBack = blocks.find((x) => x.side === 'Back') ?? null;

    this.selectedProgress =
      this.selectedProgresses.find((x) => x.cardId === deckCard.cardId) ?? null;
  }

  goToPosition(increment: number): void {
    if (!this.selectedDeckCards.length) {
      return;
    }

    const index = this.selectedDeckCards.findIndex(
      (x) => x.cardId === this.selectedDeckCard?.cardId,
    );
    const cardLength = this.selectedDeckCards.length - 1;
    let newIndex = increment === 0 ? 0 : index + increment;
    newIndex = newIndex > cardLength ? 0 : newIndex < 0 ? cardLength : newIndex;

    if (newIndex === index) {
      return;
    }

    this.selectedDeckCard = this.selectedDeckCards[newIndex];
    this.changeCardValues();
  }

  setDifficulty(difficulty: 'Easy' | 'Medium' | 'Hard'): void {
    if (!this.selectedDeckCard || !this.selectedDeck) {
      return;
    }

    this.selectedDeckCard.difficulty = difficulty;

    const deck = this.selectedSubDeck ?? this.selectedDeck;

    const request: DeckRequest = {
      deck: deck,
      deckCards: this.selectedDeckCards,
      deckChildren: []
    }

    this.deckService.edit(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  resetProgressWarning(): void {
    if (!this.selectedDeck) return;

    this.dialogRef = this.dialog.open(WarningDialog, {
      data: {
        question: 'Are you sure you want to reset the deck progress?',
        title: 'Reset Progress',
      },
    });

    this.dialogRef
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.resetProgress()),
        finalize(() => (this.dialogRef = null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  private getDeckContext(): { deckId: string; deckListId: string } | null {
    if (!this.selectedDeck) {
      return null;
    }

    if (this.selectedSubDeck) {
      return {
        deckId: this.selectedSubDeck.id,
        deckListId: this.selectedDeck.id,
      };
    }

    return {
      deckId: this.selectedDeck.id,
      deckListId: DeckContext.DeckOnly,
    };
  }

  resetProgress(): Observable<void> {
    const context = this.getDeckContext();

    if (!context) {
      return of(void 0);
    }

    let resetDate = new Date();
    resetDate.setDate(resetDate.getDate() + 1);

    return this.progressService.reset({
      ...context,
      nextReview: resetDate,
    });
  }

  review(interval: number, unit: 'Minutes' | 'Hours' | 'Days'): void {
    this.setNextReview(interval, unit).pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  setNextReview(interval: number, intervalValue: 'Minutes' | 'Hours' | 'Days'): Observable<void> {
    const context = this.getDeckContext();

    if (!this.selectedCard || !context) {
      return of(void 0);
    }

    let now = new Date();
    if (intervalValue === 'Days') {
      now.setDate(now.getDate() + interval);
    } else if (intervalValue === 'Hours') {
      now.setHours(now.getHours() + interval);
    } else {
      now.setMinutes(now.getMinutes() + interval);
    }

    let progress: CardProgress = {
      id: this.selectedProgress ? this.selectedProgress.id : crypto.randomUUID(),
      cardId: this.selectedProgress ? this.selectedProgress.cardId : this.selectedCard.id,
      deckId: this.selectedProgress ? this.selectedProgress.deckId : context.deckId,
      deckListId: this.selectedProgress ? this.selectedProgress.deckListId : context.deckListId,
      lastReviewed: new Date(),
      nextReview: now,
      interval: interval,
      intervalUnit: intervalValue,
      reviewCount: (this.selectedProgress?.reviewCount ?? 0) + 1,
      version: this.selectedProgress ? this.selectedProgress.version : 1
    };

    const request: ReviewProgressRequest = {
      progress: progress,
    };

    return this.progressService.review(request).pipe(
      tap(() => {
        const index = this.selectedProgresses.findIndex((x) => x.cardId === progress.cardId);

        if (index >= 0) {
          this.selectedProgresses[index] = progress;
        } else {
          this.selectedProgresses.push(progress);
        }

        this.selectedDeckCards = this.selectedDeckCards.filter((x) => x.cardId !== progress.cardId);

        this.selectedDeckCard = this.selectedDeckCards[0] ?? null;
        this.changeCardValues();
      }),
    );
  }

  customNextReview(): void {
    this.dialogRef = this.dialog.open(CustomReviewDialog);

    this.dialogRef
      .afterClosed()
      .pipe(
        filter((result): result is ReviewInterval => !!result),
        switchMap((result) => this.setNextReview(result.interval, result.intervalUnit)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }
}
