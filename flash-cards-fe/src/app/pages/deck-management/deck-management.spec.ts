import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DeckManagement } from './deck-management';

describe('DeckManagement', () => {
  let component: DeckManagement;
  let fixture: ComponentFixture<DeckManagement>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DeckManagement],
    }).compileComponents();

    fixture = TestBed.createComponent(DeckManagement);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
