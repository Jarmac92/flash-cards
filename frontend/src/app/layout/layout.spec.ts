import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Layout } from './layout';
import { provideRouter } from '@angular/router';
import { DummyComponent } from '../../test/components/dummy.component';

describe('Layout', () => {
  let component: Layout;
  let fixture: ComponentFixture<Layout>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Layout],
      providers: [
        provideRouter([
          { path: 'study', component: DummyComponent },
          { path: 'cards', component: DummyComponent },
          { path: 'decks', component: DummyComponent },
        ])
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Layout);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    const fixture = TestBed.createComponent(Layout);
    const component = fixture.componentInstance;

    fixture.detectChanges();

    expect(component).toBeTruthy();
  });
});
