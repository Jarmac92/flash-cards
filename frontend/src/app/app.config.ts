import {
  ApplicationConfig,
  inject,
  Injector,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { DbService } from './core/services/db.service';
import { DexieService, LocalStateService, SyncService } from './core/services';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { errorInterceptor } from './core/interceptors';
import { firstValueFrom } from 'rxjs';

async function initializeApp() {
  const injector = inject(Injector);
  const db = inject(DbService);
  const localState = inject(LocalStateService);
  
  await db.createDB();
  await firstValueFrom(localState.initialize());

  injector.get(SyncService);
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    { provide: DbService, useExisting: DexieService },
    provideAppInitializer(initializeApp),
    provideHttpClient(withInterceptors([errorInterceptor])),
  ],
};
