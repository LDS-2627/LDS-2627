import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FiltroLigacoes, Ligacao, parCanonico } from '../models/ligacao';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Ligações entre localizações do mesmo armazém (F003, ecrã W-ADM-05 do protótipo).
// Só o Administrador na Web tem acesso; quem decide é a API, não este serviço.
@Service()
export class LigacaoService {
  private readonly api = inject(ApiClient);

  // F003 — GET /ligacoes. Sem armazemId, devolve as ligações de todos os armazéns.
  listarLigacoes(filtro: FiltroLigacoes): Promise<Pagina<Ligacao>> {
    const parametros: Record<string, string | number | boolean> = {
      numeroPagina: filtro.numeroPagina,
      tamanhoPagina: filtro.tamanhoPagina,
    };
    if (filtro.armazemId !== undefined) {
      parametros['armazemId'] = filtro.armazemId;
    }
    return firstValueFrom(this.api.get<Pagina<Ligacao>>('ligacoes', parametros));
  }

  // F003 — PUT /ligacoes/{A}/{B}, com A < B. A ordem de origem e destino não importa.
  // Atenção: a API não recusa uma ligação que já existe; devolve-a como se a criasse.
  // A recusa da ligação repetida (critério da I062) tem de ser feita pelo ecrã.
  criarLigacao(origemId: Id, destinoId: Id): Promise<Ligacao> {
    const [a, b] = parCanonico(origemId, destinoId);
    return firstValueFrom(this.api.put<Ligacao>(`ligacoes/${a}/${b}`, {}));
  }

  // F003 — DELETE /ligacoes/{A}/{B}, com A < B. Remove só a ligação; não mexe no stock.
  async removerLigacao(origemId: Id, destinoId: Id): Promise<void> {
    const [a, b] = parCanonico(origemId, destinoId);
    await firstValueFrom(this.api.delete(`ligacoes/${a}/${b}`));
  }
}
