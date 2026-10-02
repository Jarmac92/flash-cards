import { Component, computed, inject, signal } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import {
  CardBlock,
  CardBlockMarkupLength,
  CardBlockTextLength,
  FlashCard,
  FlashCardNameLength,
} from '../../models';
import {
  applyWhen,
  disabled,
  form,
  FormField,
  maxLength,
  required,
  validate,
} from '@angular/forms/signals';
import { DeckCardService } from '../../../deck-cards/services/deck-card.service';
import { DeckService } from '../../../decks/services/deck.service';
import { map } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { CardRequest } from '../../api';
import { DeckCard } from '../../../deck-cards/models';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { toSignal } from '@angular/core/rxjs-interop';

interface CardData {
  name: string;
  frontType: 'Text' | 'Image' | 'Markup';
  frontTextValue: string;
  backType: 'Text' | 'Image' | 'Markup';
  backTextValue: string;
  decks: string[];
}

@Component({
  selector: 'app-add-edit-card-dialog',
  imports: [
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatButtonModule,
    FormField,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule
  ],
  templateUrl: './add-edit-card-dialog.html',
  styleUrl: './add-edit-card-dialog.scss',
})
export class AddEditCardDialog {
  private readonly dialogRef = inject(MatDialogRef);
  private readonly deckCardService = inject(DeckCardService);
  private readonly deckService = inject(DeckService);

  data = inject<{ card: FlashCard; blocks: CardBlock[] } | null>(MAT_DIALOG_DATA, {
    optional: true,
  });

  editCard: FlashCard | null = null;
  editFrontBlock: CardBlock | null = null;
  editBackBlock: CardBlock | null = null;
  editDeckCards: DeckCard[] = [];

  decks$ = this.deckService.decks$.pipe(
    map((decks) =>
      decks
        .filter((deck) => !deck.deletedAt)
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

  readonly selectedDeckIds = computed(() => this.cardForm.decks().value() ?? []);

  readonly firstSelectedDeckName = computed(() => {
    const firstId = this.selectedDeckIds().at(0);
    return firstId ? (this.deckNameById().get(firstId) ?? '') : '';
  });

  blockTypes = ['Text', 'Image', 'Markup'];

  cardModel = signal<CardData>({
    name: '',
    frontType: 'Text',
    frontTextValue: '',
    backType: 'Text',
    backTextValue: '',
    decks: [],
  });

  cardForm = form(this.cardModel, (schemaPath) => {
    required(schemaPath.name, { message: 'Name is required.' });
    maxLength(schemaPath.name, FlashCardNameLength, {
      message: `Name cannot exceed ${FlashCardNameLength} characters`
    });

    disabled(schemaPath.frontType);
    disabled(schemaPath.backType);

    applyWhen(
      schemaPath.frontTextValue,
      ({ valueOf }) => valueOf(schemaPath.frontType) === 'Text',
      (field) => {
        this.textBlockRules('Front', CardBlockTextLength)(field);
      },
    );

    applyWhen(
      schemaPath.frontTextValue,
      ({ valueOf }) => valueOf(schemaPath.frontType) === 'Markup',
      (field) => {
        this.textBlockRules('Front', CardBlockMarkupLength)(field);
      },
    );

    applyWhen(
      schemaPath.backTextValue,
      ({ valueOf }) => valueOf(schemaPath.backType) === 'Text',
      (field) => {
        this.textBlockRules('Back', CardBlockTextLength)(field);
      },
    );

    applyWhen(
      schemaPath.backTextValue,
      ({ valueOf }) => valueOf(schemaPath.backType) === 'Markup',
      (field) => {
        this.textBlockRules('Back', CardBlockMarkupLength)(field);
      },
    );
  });

  private textBlockRules(label: 'Front' | 'Back', maxLengthValue: number) {
    return (field: any) => {
      required(field, { message: `${label} value is required.` });

      validate(field, ({ value }) => {
        const text = value();

        if (typeof text === 'string' && text.length > maxLengthValue) {
          return {
            kind: 'maxLength',
            message: `${label} value cannot exceed ${maxLengthValue} characters`,
          };
        }

        return null;
      });
    };
  }

  title = signal('Add Card');

  ngOnInit(): void {
    if (this.data) {
      this.title.set('Edit Card');
      this.editCard = this.data.card;
      const front = this.data.blocks.find((b) => b.side === 'Front');
      const back = this.data.blocks.find((b) => b.side === 'Back');

      if (!front || !back) {
        this.dialogRef.close();
        return;
      }

      this.editFrontBlock = front;
      this.editBackBlock = back;

      this.editDeckCards = this.deckCardService
        .getDeckCardsByCard(this.editCard.id)
        .filter((dc) => !this.deckService.deckDeleted(dc.deckId));

      this.cardModel.set({
        name: this.editCard.name,
        frontType: this.editFrontBlock.type,
        frontTextValue: this.editFrontBlock.textValue ?? '',
        backType: this.editBackBlock.type,
        backTextValue: this.editBackBlock.textValue ?? '',
        decks: this.editDeckCards.map((dc) => dc.deckId),
      });
    }
  }

  save(): void {
    const form = this.cardForm();
    form.markAsTouched();

    if (form.invalid()) {
      return;
    }

    const data = this.cardModel();
    const now = new Date();
    const cardId = this.editCard?.id ?? crypto.randomUUID();

    const saveCard: FlashCard = {
      id: cardId,
      name: data.name.trim(),
      createdAt: this.editCard?.createdAt ?? now,
      updatedAt: now,
      deletedAt: null,
      version: this.editCard?.version ?? 1
    };

    const blocks: CardBlock[] = [
      {
        id: this.editFrontBlock?.id ?? crypto.randomUUID(),
        cardId,
        side: 'Front',
        type: data.frontType,
        textValue: data.frontTextValue.trim() === '' ? null : data.frontTextValue,
        imageId: null,
      },
      {
        id: this.editBackBlock?.id ?? crypto.randomUUID(),
        cardId,
        side: 'Back',
        type: data.backType,
        textValue: data.backTextValue.trim() === '' ? null : data.backTextValue,
        imageId: null,
      },
    ];

    const existingByDeckId = new Map(this.editDeckCards.map((dc) => [dc.deckId, dc]));

    const deckCards: DeckCard[] = data.decks.map((deckId) => {
      const existing = existingByDeckId.get(deckId);

      if (existing) {
        return existing;
      }

      return {
        cardId,
        deckId,
        difficulty: 'Easy',
        position: this.deckCardService.getLastPosition(deckId) + 1,
      };
    });

    const request: CardRequest = {
      card: saveCard,
      blocks,
      deckCards,
    };

    this.dialogRef.close(request);
  }
}
