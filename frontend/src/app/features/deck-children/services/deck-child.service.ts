import { inject, Injectable } from '@angular/core';
import { DeckChild } from '../models';
import { Observable } from 'rxjs';
import { LocalStateService } from '../../../core/services';

@Injectable({
  providedIn: 'root',
})
export class DeckChildService {
  private readonly localState = inject(LocalStateService);

  public readonly deckChildren$ = this.localState.deckChildren$;

  getDeckChildrenByParent(deckId: string): DeckChild[] {
    return this.localState.getDeckChildrenByParent(deckId);
  }
}
