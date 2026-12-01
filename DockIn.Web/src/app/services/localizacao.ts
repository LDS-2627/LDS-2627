import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  DadosLocalizacao,
  FiltroLocalizacoes,
  Localizacao,
  NovaLocalizacao,
} from '../models/localizacao';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Gestão de localizações pelo Administrador (F003, ecrãs W-ADM-03/04 do protótipo).
// Separado por recurso, como o ArmazemService (I060).
// Só o Administrador na Web tem acesso; quem decide é a API, não este serviço.
@Service()
export class LocalizacaoService {
  private readonly api = inject(ApiClient);

  // F003 — GET /localizacoes. Filtros vazios não são enviados.
  listarLocalizacoes(filtro: FiltroLocalizacoes): Promise<Pagina<Localizacao>> {
    const parametros: Record<string, string | number | boolean> = {
      numeroPagina: filtro.numeroPagina,
      tamanhoPagina: filtro.tamanhoPagina,
    };
    if (filtro.armazemId !== undefined) {
      parametros['armazemId'] = filtro.armazemId;
    }
    if (filtro.ativa !== undefined) {
      parametros['ativa'] = filtro.ativa;
    }
    return firstValueFrom(this.api.get<Pagina<Localizacao>>('localizacoes', parametros));
  }

  // F006 — GET /armazens/{armazemId}/localizacoes. Localizações de um armazém concreto, para o
  // Gestor de Stock escolher destinos na alocação. Armazém inexistente: 404 da API.
  listarDoArmazem(
    armazemId: Id,
    filtro: Omit<FiltroLocalizacoes, 'armazemId'>,
  ): Promise<Pagina<Localizacao>> {
    const parametros: Record<string, string | number | boolean> = {
      numeroPagina: filtro.numeroPagina,
      tamanhoPagina: filtro.tamanhoPagina,
    };
    if (filtro.ativa !== undefined) {
      parametros['ativa'] = filtro.ativa;
    }
    return firstValueFrom(
      this.api.get<Pagina<Localizacao>>(
        `armazens/${encodeURIComponent(armazemId)}/localizacoes`,
        parametros,
      ),
    );
  }

  // F003 — POST /localizacoes. A localização é criada ativa.
  // Código repetido no armazém: 409 REFERENCIA_DUPLICADA; armazém inativo: recusado pela API.
  criarLocalizacao(dados: NovaLocalizacao): Promise<Localizacao> {
    return firstValueFrom(this.api.post<Localizacao>('localizacoes', dados));
  }

  // F003 — PUT /localizacoes/{id}. Altera código e tipo; o armazém não muda.
  atualizarLocalizacao(id: Id, dados: DadosLocalizacao): Promise<Localizacao> {
    return firstValueFrom(this.api.put<Localizacao>(`localizacoes/${id}`, dados));
  }

  // F003 — PUT /localizacoes/{id}/estado. O corpo usa "ativa". Inativar não apaga registos.
  alterarEstadoLocalizacao(id: Id, ativa: boolean): Promise<Localizacao> {
    return firstValueFrom(this.api.put<Localizacao>(`localizacoes/${id}/estado`, { ativa }));
  }
}
