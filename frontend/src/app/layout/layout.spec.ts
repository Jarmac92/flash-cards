import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Layout } from './layout';
import { provideRouter } from '@angular/router';
import { DummyComponent } from '../../test/components/dummy.component';
import { createMockSyncService } from '../../test/mocks';
import { SyncService } from '../core/services';

describe('Layout', () => {
  let component: Layout;
  let fixture: ComponentFixture<Layout>;
  let syncService: ReturnType<typeof createMockSyncService>;

  beforeEach(async () => {
    syncService = createMockSyncService();

    await TestBed.configureTestingModule({
      imports: [Layout],
      providers: [
        [
          {provide: SyncService, useValue: syncService}
        ],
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
