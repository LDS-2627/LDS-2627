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
