import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface Configuracao {
  apiBaseUrl: string;
}

// Lê public/config.json no arranque: a URL da API muda sem recompilar.
@Service()
export class Config {
  private readonly http = inject(HttpClient);
  private configuracao: Configuracao | null = null;

  get apiBaseUrl(): string {
    if (!this.configuracao) {
      throw new Error('A configuração ainda não foi carregada.');
    }

    return this.configuracao.apiBaseUrl;
  }

  async carregar(): Promise<void> {
    const lida = await firstValueFrom(this.http.get<Partial<Configuracao>>('config.json'));

    if (typeof lida.apiBaseUrl !== 'string' || lida.apiBaseUrl.trim() === '') {
      throw new Error('config.json tem de indicar apiBaseUrl.');
    }

    this.configuracao = { apiBaseUrl: lida.apiBaseUrl.trim().replace(/\/+$/, '') };
  }
}
