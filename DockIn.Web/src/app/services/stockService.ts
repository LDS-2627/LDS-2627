import {inject, Service} from '@angular/core';
import {firstValueFrom} from 'rxjs';
import {Artigo, ExistenciaPesquisa, LocalizacaoExistencias} from '../models/inventario';
import {Id, Pagina, Quantidade} from '../models/tipos-api';
import {ApiClient} from './api-client';
import {AlocacaoStock, ExistenciaAlocadaDTO} from '../models/alocacaoStock';

// StockConsultaService no I010: consultas de existências do Gestor (F005, F011). Só leitura.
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

  alocarProdutos(loteId: Id, origem: Id, destino: Id, quantidade: Quantidade): Promise<AlocacaoStock> {
    return firstValueFrom(
      this.api.post<AlocacaoStock>('inventario/alocacoes', {
        loteId,
        origem,
        destino,
        quantidade
      })
    )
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
