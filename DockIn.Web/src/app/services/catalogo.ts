import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { DadosArtigo, FiltroArtigos } from '../models/catalogo';
import { Artigo } from '../models/inventario';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Catálogo de artigos gerido pelo Administrador (F004, ecrãs W-ADM-06/07 do protótipo).
// O modelo de classes Web (I010) prevê um único AdministracaoService; separado por recurso,
// tal como o ArmazemService da I060. Quem autoriza é a API, não este serviço.
@Service()
export class CatalogoService {
  private readonly api = inject(ApiClient);

  // F004 — GET /catalogo/artigos. Filtros vazios não são enviados.
  listarArtigos(filtro: FiltroArtigos): Promise<Pagina<Artigo>> {
    const parametros: Record<string, string | number | boolean> = {
      numeroPagina: filtro.numeroPagina,
      tamanhoPagina: filtro.tamanhoPagina,
    };
    const pesquisa = filtro.pesquisa?.trim();
    if (pesquisa) {
      parametros['pesquisa'] = pesquisa;
    }
    if (filtro.ativo !== undefined) {
      parametros['ativo'] = filtro.ativo;
    }
    return firstValueFrom(this.api.get<Pagina<Artigo>>('catalogo/artigos', parametros));
  }

  // F004 — POST /catalogo/artigos. O artigo é criado ativo.
  criarArtigo(dados: DadosArtigo): Promise<Artigo> {
    return firstValueFrom(this.api.post<Artigo>('catalogo/artigos', dados));
  }

  // F004 — PUT /catalogo/artigos/{id}. A API recusa (409) mudar a unidade de um artigo com
  // lotes ou licitações, ou a exigência de validade de um artigo com lotes.
  atualizarArtigo(id: Id, dados: DadosArtigo): Promise<Artigo> {
    return firstValueFrom(this.api.put<Artigo>(`catalogo/artigos/${id}`, dados));
  }

  // F004 — PUT /catalogo/artigos/{id}/estado. Desativar não apaga o artigo nem os registos.
  alterarEstadoArtigo(id: Id, ativo: boolean): Promise<Artigo> {
    return firstValueFrom(this.api.put<Artigo>(`catalogo/artigos/${id}/estado`, { ativo }));
  }
}
