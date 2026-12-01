import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CriarLicitacao, EncerrarLicitacao, Licitacao, Proposta } from '../models/licitacoes';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

@Service()
export class LicitacoesService {
  private readonly api = inject(ApiClient);

  criar(pedido: CriarLicitacao): Promise<Licitacao> {
    return firstValueFrom(this.api.post<Licitacao>('licitacoes', pedido));
  }

  // F015–F018 — GET /licitacoes/abertas: vista completa das abertas, só para o Gestor de Stock.
  abertas(numeroPagina: number, tamanhoPagina = 10): Promise<Pagina<Licitacao>> {
    return firstValueFrom(
      this.api.get<Pagina<Licitacao>>('licitacoes/abertas', { numeroPagina, tamanhoPagina }),
    );
  }

  consultar(id: Id): Promise<Licitacao> {
    return firstValueFrom(this.api.get<Licitacao>(`licitacoes/${encodeURIComponent(id)}`));
  }

  propostas(id: Id, numeroPagina: number): Promise<Pagina<Proposta>> {
    return firstValueFrom(
      this.api.get<Pagina<Proposta>>(`licitacoes/${encodeURIComponent(id)}/propostas`, {
        numeroPagina,
        tamanhoPagina: 10,
      }),
    );
  }

  encerrar(id: Id, pedido: EncerrarLicitacao): Promise<Licitacao> {
    return firstValueFrom(
      this.api.post<Licitacao>(`licitacoes/${encodeURIComponent(id)}/encerramento`, pedido),
    );
  }
}
