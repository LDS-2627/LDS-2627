import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { Config } from './config';
import { paraErroApi } from '../models/erro-api';

type Parametros = Record<string, string | number | boolean>;

// Ponto único de acesso à API: monta a URL e converte qualquer falha num ErroApi.
@Service()
export class ApiClient {
  private readonly http = inject(HttpClient);
  private readonly config = inject(Config);

  get<T>(caminho: string, parametros?: Parametros): Observable<T> {
    const params = parametros ? new HttpParams({ fromObject: parametros }) : undefined;
    return this.tratar(this.http.get<T>(this.url(caminho), { params }));
  }

  post<T>(caminho: string, corpo: unknown): Observable<T> {
    return this.tratar(this.http.post<T>(this.url(caminho), corpo));
  }

  put<T>(caminho: string, corpo: unknown): Observable<T> {
    return this.tratar(this.http.put<T>(this.url(caminho), corpo));
  }

  delete<T = void>(caminho: string): Observable<T> {
    return this.tratar(this.http.delete<T>(this.url(caminho)));
  }

  url(caminho: string): string {
    return `${this.config.apiBaseUrl}/${caminho.replace(/^\/+/, '')}`;
  }

  private tratar<T>(pedido: Observable<T>): Observable<T> {
    return pedido.pipe(catchError((erro: unknown) => throwError(() => paraErroApi(erro))));
  }
}
