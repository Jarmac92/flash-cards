import { inject, Injectable } from '@angular/core';
import { DeckChild } from '../models';
import { Observable } from 'rxjs';
import { DbService, LocalStateService } from '../../../core/services';

@Injectable({
  providedIn: 'root',
})
export class DeckChildService {
  private readonly db = inject(DbService);
  private readonly localState = inject(LocalStateService);

  public readonly deckChildren$ = this.localState.deckChildren$;

  refresh(): Observable<void> {
    return this.localState.refreshDeckChildren();
  }

  getDeckChildrenByParent(deckId: string): DeckChild[] {
    return this.localState.getDeckChildrenByParent(deckId);
  }
}
