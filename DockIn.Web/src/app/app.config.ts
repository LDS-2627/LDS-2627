import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { sessaoInterceptor } from './core/sessao-interceptor';
import { Config } from './services/config';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([sessaoInterceptor])),
    provideRouter(routes),
    provideAppInitializer(() => inject(Config).carregar()),
  ],
};
