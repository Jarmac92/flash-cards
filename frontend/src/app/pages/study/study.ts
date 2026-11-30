import { ChangeDetectorRef, Component, computed, DestroyRef, inject, signal } from '@angular/core';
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
import { combineLatest, filter, finalize, map, Observable, of, switchMap, tap } from 'rxjs';
import { DeckService } from '../../features/decks/services/deck.service';
import { CardService } from '../../features/cards/services/card.service';
import { DeckCardService } from '../../features/deck-cards/services/deck-card.service';
import { DeckChildService } from '../../features/deck-children/services/deck-child.service';
import { CardProgressService } from '../../features/card-progress/services/card-progress.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ResetProgressRequest, ReviewProgressRequest } from '../../features/card-progress/api';
import { DeckRequest } from '../../features/decks/api/deck-request.model';
import { ToastService } from '../../core/services/toast.service';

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
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly difficultySelect = ['Easy', 'Medium', 'Hard'] as const;

  readonly decks = signal<Deck[]>([]);

  readonly selectedDeck = signal<Deck | null>(null);
  readonly selectedSubDeck = signal<Deck | null>(null);

  readonly selectedDeckCards = signal<DeckCard[]>([]);
  readonly selectedDeckCard = signal<DeckCard | null>(null);

  readonly selectedProgresses = signal<CardProgress[]>([]);

  readonly selectedCard = signal<FlashCard | null>(null);
  readonly selectedFront = signal<CardBlock | null>(null);
  readonly selectedBack = signal<CardBlock | null>(null);

  readonly isExpanded = signal(false);

  readonly subDecks = computed(() => {
    const deck = this.selectedDeck();

    if (!deck || deck.type !== 'DeckList') {
      return [];
    }

    const deckChildren = this.deckChildService.getDeckChildrenByParent(deck.id);

    const childIds = new Set(deckChildren.map((x) => x.childDeckId));

    return this.decks().filter((x) => childIds.has(x.id));
  });

  readonly selectedProgress = computed(() => {
    const deckCard = this.selectedDeckCard();

    if (!deckCard) {
      return null;
    }

    return this.selectedProgresses().find((x) => x.cardId === deckCard.cardId) ?? null;
  });

  readonly deckContext = computed(() => {
    const deck = this.selectedDeck();

    if (!deck) {
      return null;
    }

    const subDeck = this.selectedSubDeck();

    if (subDeck) {
      return {
        deckId: subDeck.id,
        deckListId: deck.id,
      };
    }

    return {
      deckId: deck.id,
      deckListId: DeckContext.DeckOnly,
    };
  });

  readonly selectedCardIndex = computed(() => {
    const card = this.selectedDeckCard();

    if (!card) return 0;

    const index = this.selectedDeckCards().findIndex((item) => item.cardId === card.cardId);

    return index === -1 ? 0 : index + 1;
  });

  ngOnDestroy(): void {
    this.dialogRef?.close();
  }

  ngOnInit(): void {
    combineLatest([
      this.deckService.decks$,
      this.progressService.progress$
    ])
      .pipe(
        map(([decks]) =>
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
        this.decks.set(decks);

        const selectedDeck =
          decks.find((x) => x.id === this.selectedDeck()?.id) ?? decks[0] ?? null;

        this.changeDeck(selectedDeck);
      });
  }

  changeDeck(deck: Deck | null): void {
    this.selectedDeck.set(deck);

    if (!deck) {
      this.clearSelection();
      return;
    }

    if (deck.type === 'DeckList') {
      const previousSubDeckId = this.selectedSubDeck()?.id;

      const subDecks = this.subDecks();

      const selectedSubDeck =
        subDecks.find((x) => x.id === previousSubDeckId) ?? subDecks[0] ?? null;

      this.selectedSubDeck.set(selectedSubDeck);

      if (selectedSubDeck) {
        this.changeValues(selectedSubDeck.id, deck.id);
      } else {
        this.selectedProgresses.set([]);
        this.selectedDeckCards.set([]);
        this.selectedDeckCard.set(null);
        this.changeCardValues();
      }

      return;
    }

    this.selectedSubDeck.set(null);
    this.changeValues(deck.id);
  }

  private clearSelection(): void {
    this.selectedSubDeck.set(null);
    this.selectedProgresses.set([]);
    this.selectedDeckCards.set([]);
    this.selectedDeckCard.set(null);

    this.changeCardValues();
  }

  changeSubDeck(deck: Deck): void {
    this.selectedSubDeck.set(deck);

    const selectedDeck = this.selectedDeck();

    if (selectedDeck) {
      this.changeValues(deck.id, selectedDeck.id);
    }
  }

  changeValues(deckId: string, deckListId: string = DeckContext.DeckOnly): void {
    const progresses = this.progressService.getDeckProgress(deckId, deckListId) ?? [];

    const deckCards = this.deckCardService.getDeckCardsByDeck(deckId);

    const now = new Date();

    const dueDeckCards = deckCards.filter((deckCard) => {
      const progress = progresses.find((x) => x.cardId === deckCard.cardId);

      return !progress || this.isProgressDue(progress, now);
    });

    this.selectedProgresses.set(progresses);
    this.selectedDeckCards.set(dueDeckCards);
    this.selectedDeckCard.set(dueDeckCards[0] ?? null);

    this.changeCardValues();
  }

  private isProgressDue(progress: CardProgress, now: Date): boolean {
    return new Date(progress.nextReview) <= now;
  }

  changeCardValues(): void {
    const deckCard = this.selectedDeckCard();

    if (!deckCard) {
      this.selectedCard.set(null);
      this.selectedFront.set(null);
      this.selectedBack.set(null);
      return;
    }

    this.isExpanded.set(false);

    const card = this.cardService.getCard(deckCard.cardId) ?? null;

    const blocks = this.cardService.getBlocks(deckCard.cardId);

    this.selectedCard.set(card);

    this.selectedFront.set(blocks.find((x) => x.side === 'Front') ?? null);

    this.selectedBack.set(blocks.find((x) => x.side === 'Back') ?? null);
  }

  goToPosition(increment: number): void {
    const deckCards = this.selectedDeckCards();

    if (!deckCards.length) {
      return;
    }

    const index = deckCards.findIndex((x) => x.cardId === this.selectedDeckCard()?.cardId);

    const cardLength = deckCards.length - 1;

    let newIndex = increment === 0 ? 0 : index + increment;

    newIndex = newIndex > cardLength ? 0 : newIndex < 0 ? cardLength : newIndex;

    if (newIndex === index) {
      return;
    }

    this.selectedDeckCard.set(deckCards[newIndex]);

    this.changeCardValues();
  }

  setDifficulty(difficulty: 'Easy' | 'Medium' | 'Hard'): void {
    const selectedDeckCard = this.selectedDeckCard();
    const selectedDeck = this.selectedDeck();

    if (!selectedDeckCard || !selectedDeck) {
      return;
    }

    const updatedDeckCard: DeckCard = {
      ...selectedDeckCard,
      difficulty,
    };

    this.selectedDeckCard.set(updatedDeckCard);

    this.selectedDeckCards.update((deckCards) =>
      deckCards.map((deckCard) =>
        deckCard.cardId === updatedDeckCard.cardId ? updatedDeckCard : deckCard,
      ),
    );

    const deck = this.selectedSubDeck() ?? selectedDeck;

    const request: DeckRequest = {
      deck,
      deckCards: this.selectedDeckCards(),
      deckChildren: [],
    };

    this.deckService.edit(request).pipe(
      tap(() => this.toast.success('Difficulty changed successfully.')),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe();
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
        switchMap(() => this.resetProgress().pipe(
          tap(() => this.toast.success('Cards reset successfully.'))
        )),
        finalize(() => (this.dialogRef = null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  resetProgress(): Observable<void> {
    const context = this.deckContext();

    if (!context) {
      return of(void 0);
    }

    let resetDate = new Date();

    return this.progressService.reset({
      ...context,
      nextReview: resetDate,
    });
  }

  review(interval: number, unit: 'Minutes' | 'Hours' | 'Days'): void {
    this.setNextReview(interval, unit).pipe(
      tap(() => this.toast.success(`Review set for ${interval} ${interval === 1 ? unit.substring(0, unit.length - 1) : unit}`)),
      takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  setNextReview(interval: number, intervalValue: 'Minutes' | 'Hours' | 'Days'): Observable<void> {
    const context = this.deckContext();
    const selectedCard = this.selectedCard();
    const selectedProgress = this.selectedProgress();

    if (!selectedCard || !context) {
      return of(void 0);
    }

    const now = new Date();

    if (intervalValue === 'Days') {
      now.setDate(now.getDate() + interval);
    } else if (intervalValue === 'Hours') {
      now.setHours(now.getHours() + interval);
    } else {
      now.setMinutes(now.getMinutes() + interval);
    }

    const progress: CardProgress = {
      id: selectedProgress?.id ?? crypto.randomUUID(),

      cardId: selectedProgress?.cardId ?? selectedCard.id,

      deckId: selectedProgress?.deckId ?? context.deckId,

      deckListId: selectedProgress?.deckListId ?? context.deckListId,

      lastReviewed: new Date(),
      nextReview: now,
      interval,
      intervalUnit: intervalValue,
      reviewCount: (selectedProgress?.reviewCount ?? 0) + 1,
      version: selectedProgress?.version ?? 1,
    };

    const request: ReviewProgressRequest = {
      progress,
    };

    return this.progressService.review(request).pipe(
      tap(() => {
        this.selectedProgresses.update((progresses) => {
          const exists = progresses.some((x) => x.cardId === progress.cardId);

          if (!exists) {
            return [...progresses, progress];
          }

          return progresses.map((x) => (x.cardId === progress.cardId ? progress : x));
        });

        this.selectedDeckCards.update((cards) => cards.filter((x) => x.cardId !== progress.cardId));

        this.selectedDeckCard.set(this.selectedDeckCards()[0] ?? null);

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
        switchMap((result) => this.setNextReview(result.interval, result.intervalUnit).pipe(
          tap(() => this.toast.success(`Review set for ${result.interval} ${result.interval === 1 ? result.intervalUnit.substring(0, result.intervalUnit.length - 1) : result.intervalUnit}`))
        )),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.dialogRef = null)),
      )
      .subscribe();
  }
}
