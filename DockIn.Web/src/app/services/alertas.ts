import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AlertaStockBaixo, PaginaValidades } from '../models/alertas';
import { Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Alertas do Gestor de Stock (F009, F010). Só leitura: os alertas são calculados pela API.
@Service()
export class AlertasService {
  private readonly api = inject(ApiClient);

  // F009 — a pesquisa procura no artigo, no lote e na localização.
  consultarValidades(
    numeroPagina: number,
    tamanhoPagina: number,
    pesquisa: string,
  ): Promise<PaginaValidades> {
    return firstValueFrom(
      this.api.get<PaginaValidades>('alertas/validade', { numeroPagina, tamanhoPagina, pesquisa }),
    );
  }

  // F010 — a pesquisa procura no nome do artigo.
  consultarStockBaixo(
    numeroPagina: number,
    tamanhoPagina: number,
    pesquisa: string,
  ): Promise<Pagina<AlertaStockBaixo>> {
    return firstValueFrom(
      this.api.get<Pagina<AlertaStockBaixo>>('alertas/stock-baixo', {
        numeroPagina,
        tamanhoPagina,
        pesquisa,
      }),
    );
  }
}
