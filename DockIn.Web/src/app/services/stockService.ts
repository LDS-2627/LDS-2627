import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Artigo, ExistenciaPesquisa, LocalizacaoExistencias } from '../models/inventario';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';
import { AlocacaoStock, PedidoAlocacao } from '../models/alocacaoStock';

// StockConsultaService e StockGestaoService no I010: consultas de existências do Gestor
// (F005, F011) e alocação de stock (F006). A Web não altera saldos localmente.
@Service()
export class StockService {
  private readonly api = inject(ApiClient);

  // F011 — GET /inventario/stock. A pesquisa procura no artigo, no lote e na localização.
  pesquisarExistencias(
    numeroPagina: number,
    tamanhoPagina: number,
    pesquisa: string,
  ): Promise<Pagina<ExistenciaPesquisa>> {
    return firstValueFrom(
      this.api.get<Pagina<ExistenciaPesquisa>>('inventario/stock', {
        numeroPagina,
        tamanhoPagina,
        pesquisa,
      }),
    );
  }

  // F005 — GET /localizacoes/{id}/stock
  consultarLocalizacao(localizacaoId: Id): Promise<LocalizacaoExistencias> {
    return firstValueFrom(
      this.api.get<LocalizacaoExistencias>(`localizacoes/${localizacaoId}/stock`),
    );
  }

  // F006 — POST /inventario/alocacoes. Só o Gestor de Stock na Web.
  // Recusas: 422 (destino inválido, quantidade fora dos limites), 404 (lote ou localização),
  // 409 (o stock foi alterado entretanto: é preciso voltar a consultar).
  alocar(pedido: PedidoAlocacao): Promise<AlocacaoStock> {
    return firstValueFrom(this.api.post<AlocacaoStock>('inventario/alocacoes', pedido));
  }

  pesquisarArtigos(
    numeroPagina: number,
    tamanhoPagina: number,
    pesquisa: string,
  ): Promise<Pagina<Artigo>> {
    return firstValueFrom(
      this.api.get<Pagina<Artigo>>('inventario/artigos', {
        numeroPagina,
        tamanhoPagina,
        pesquisa,
      }),
    );
  }
}
