import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { Config } from './config';

// Ponto único de acesso à API: os pedidos usam caminhos relativos à apiBaseUrl.
@Service()
export class ApiClient {
  private readonly http = inject(HttpClient);
  private readonly config = inject(Config);

  get<T>(caminho: string): Observable<T> {
    return this.http.get<T>(this.url(caminho));
  }

  post<T>(caminho: string, corpo: unknown): Observable<T> {
    return this.http.post<T>(this.url(caminho), corpo);
  }

  put<T>(caminho: string, corpo: unknown): Observable<T> {
    return this.http.put<T>(this.url(caminho), corpo);
  }

  delete<T = void>(caminho: string): Observable<T> {
    return this.http.delete<T>(this.url(caminho));
  }

  private url(caminho: string): string {
    return `${this.config.apiBaseUrl}/${caminho.replace(/^\/+/, '')}`;
  }
}
