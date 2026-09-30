import { Component, computed, inject, signal, ViewChild } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { DeckCardService } from '../../../deck-cards/services/deck-card.service';
import { DeckService } from '../../services/deck.service';
import { Deck, DeckDescriptionMaxLength, DeckNameMaxLength, DeckType } from '../../models';
import { CardService } from '../../../cards/services/card.service';
import { DeckChild } from '../../../deck-children/models';
import { DeckChildService } from '../../../deck-children/services/deck-child.service';
import { DeckCard } from '../../../deck-cards/models';
import { map } from 'rxjs';
import { toSignal } from '@angular/core/rxjs-interop';
import { form, FormField, maxLength, required, validate } from '@angular/forms/signals';
import { DeckRequest } from '../../api/deck-request.model';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CdkDrag, CdkDragDrop, CdkDropList, moveItemInArray } from '@angular/cdk/drag-drop';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { version } from 'typescript';

export interface DeckData {
  name: string;
  description: string;
  type: DeckType;
  cards: DeckCardData[];
  deckChildren: string[];
}

export interface DeckCardData {
  id: string;
  name: string;
  position: number;
  difficulty: 'Easy' | 'Medium' | 'Hard';
}

@Component({
  selector: 'app-add-edit-deck-dialog',
  imports: [
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatButtonModule,
    FormField,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CdkDropList,
    CdkDrag,
    MatTableModule,
    MatIconModule,
  ],
  templateUrl: './add-edit-deck-dialog.html',
  styleUrl: './add-edit-deck-dialog.scss',
})
export class AddEditDeckDialog {
  private readonly dialogRef = inject(MatDialogRef);
  private readonly deckCardService = inject(DeckCardService);
  private readonly deckService = inject(DeckService);
  private readonly cardService = inject(CardService);
  private readonly deckChildService = inject(DeckChildService);

  data = inject<{ deck: Deck } | null>(MAT_DIALOG_DATA, {
    optional: true,
  });

  editDeck: Deck | null = null;
  editDeckChildren: DeckChild[] = [];

  readonly deckTypes = [
    { label: 'Deck', value: 'Deck' },
    { label: 'Deck List', value: 'DeckList' },
  ] as const satisfies readonly {
    label: string;
    value: DeckType;
  }[];

  readonly cardDifficulties = ['Easy', 'Medium', 'Hard'];

  decks$ = this.deckService.decks$.pipe(
    map((decks) =>
      decks
        .filter(
          (deck) => !deck.deletedAt && deck.id !== this.data?.deck.id && deck.type !== 'DeckList',
        )
        .map((deck) => {
          return {
            id: deck.id,
            name: deck.name,
          };
        }),
    ),
  );

  readonly decks = toSignal(this.decks$, {
    initialValue: [],
  });

  readonly deckNameById = computed(() => new Map(this.decks().map((deck) => [deck.id, deck.name])));

  readonly selectedDeckIds = computed(() => this.deckForm.deckChildren().value() ?? []);

  readonly firstSelectedDeckName = computed(() => {
    const firstId = this.selectedDeckIds().at(0);
    return firstId ? (this.deckNameById().get(firstId) ?? '') : '';
  });

  deckModel = signal<DeckData>({
    name: '',
    description: '',
    type: 'Deck',
    cards: [],
    deckChildren: [],
  });

  deckForm = form(this.deckModel, (schemaPath) => {
    required(schemaPath.name, { message: 'Name is required.' });
    maxLength(schemaPath.name, DeckNameMaxLength, {
      message: `Name cannot exceed ${DeckNameMaxLength} characters`,
    });
    maxLength(schemaPath.description, DeckDescriptionMaxLength, {
      message: `Description cannot exceed ${DeckDescriptionMaxLength} characters`,
    });

    required(schemaPath.type);
  });

  title = signal('Add Deck');

  ngOnInit(): void {
    if (this.data) {
      this.title.set('Edit Deck');
      this.editDeck = this.data.deck;

      const editDeckCards = this.deckCardService
        .getDeckCardsByDeck(this.editDeck.id)
        .filter((dc) => !this.cardService.cardDeleted(dc.cardId))
        .map((dc) => ({
          id: dc.cardId,
          name: this.cardService.getName(dc.cardId),
          position: dc.position,
          difficulty: dc.difficulty,
        }));

      this.editDeckChildren = this.deckChildService
        .getDeckChildrenByParent(this.editDeck.id)
        .filter((dc) => !this.deckService.deckDeleted(dc.childDeckId));

      this.deckModel.set({
        name: this.editDeck.name,
        description: this.editDeck.description ?? '',
        type: this.editDeck.type,
        cards: editDeckCards,
        deckChildren: this.editDeckChildren.map((dch) => dch.childDeckId),
      });
    }
  }

  displayedColumns: string[] = ['position', 'name', 'difficulty', 'remove'];
  dataSource = computed(() => this.deckModel().cards);

  drop(event: CdkDragDrop<DeckCardData[]>): void {
    const cards = [...this.deckModel().cards];

    moveItemInArray(cards, event.previousIndex, event.currentIndex);

    this.deckModel.update((model) => ({
      ...model,
      cards: cards.map((card, position) => ({
        ...card,
        position,
      })),
    }));
  }

  removeCard(cardId: string): void {
    this.deckModel.update((model) => ({
      ...model,
      cards: model.cards
        .filter((card) => card.id !== cardId)
        .map((card, position) => ({
          ...card,
          position,
        })),
    }));
  }

  save(): void {
    const form = this.deckForm();
    form.markAsTouched();

    if (form.invalid()) {
      return;
    }

    const data = this.deckModel();
    const now = new Date();
    const deckId = this.editDeck?.id ?? crypto.randomUUID();

    const saveDeck: Deck = {
      id: deckId,
      name: data.name.trim(),
      description: data.description?.trim() || null,
      type: data.type,
      createdAt: this.editDeck?.createdAt ?? now,
      updatedAt: now,
      deletedAt: null,
      version: this.editDeck?.version ?? 1
    };

    let deckChildren: DeckChild[] = [];
    let deckCards: DeckCard[] = [];

    if (data.type === 'Deck') {
      deckCards = data.cards.map((card) => ({
        deckId,
        cardId: card.id,
        position: card.position,
        difficulty: card.difficulty,
      }));
    }

    if (data.type === 'DeckList') {
      const existingByChildDeckId = new Map(
        this.editDeckChildren.map((dc) => [dc.childDeckId, dc]),
      );

      deckChildren = data.deckChildren.map((childId) => {
        const existing = existingByChildDeckId.get(childId);

        if (existing) {
          return existing;
        }

        return {
          parentDeckId: deckId,
          childDeckId: childId,
        };
      });
    }

    const request: DeckRequest = {
      deck: saveDeck,
      deckCards: deckCards,
      deckChildren: deckChildren,
    };

    this.dialogRef.close(request);
  }
}
