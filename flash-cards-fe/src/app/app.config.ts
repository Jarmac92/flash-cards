import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { DbService } from './core/services/db.service';
import { DexieService } from './core/services';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { errorInterceptor } from './core/interceptors';

function initializeDatabase() {
  const db = inject(DbService);
  return db.createDB();
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    { provide: DbService, useExisting: DexieService },
    provideAppInitializer(initializeDatabase),
    provideHttpClient(withInterceptors([errorInterceptor]))
  ],
};
