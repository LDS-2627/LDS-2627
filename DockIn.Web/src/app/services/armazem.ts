import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Armazem, DadosArmazem, FiltroArmazens } from '../models/armazem';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Gestão de armazéns pelo Administrador (F002, ecrãs W-ADM-03/04 do protótipo).
// O modelo de classes Web (I010) prevê um único AdministracaoService; separado por recurso
// para ser mais claro e evitar conflitos com a I063 e a I064.
// Só o Administrador na Web tem acesso; quem decide é a API, não este serviço.
@Service()
export class ArmazemService {
  private readonly api = inject(ApiClient);

  // F002 — GET /armazens. Filtros vazios não são enviados.
  listarArmazens(filtro: FiltroArmazens): Promise<Pagina<Armazem>> {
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
    return firstValueFrom(this.api.get<Pagina<Armazem>>('armazens', parametros));
  }

  // F002 — GET /armazens/{id}
  obterArmazem(id: Id): Promise<Armazem> {
    return firstValueFrom(this.api.get<Armazem>(`armazens/${id}`));
  }

  // F002 — POST /armazens. O armazém é criado ativo.
  criarArmazem(dados: DadosArmazem): Promise<Armazem> {
    return firstValueFrom(this.api.post<Armazem>('armazens', dados));
  }

  // F002 — PUT /armazens/{id}. Altera nome e descrição.
  atualizarArmazem(id: Id, dados: DadosArmazem): Promise<Armazem> {
    return firstValueFrom(this.api.put<Armazem>(`armazens/${id}`, dados));
  }

  // F002 — PUT /armazens/{id}/estado. Inativar não apaga o armazém nem o histórico.
  alterarEstadoArmazem(id: Id, ativo: boolean): Promise<Armazem> {
    return firstValueFrom(this.api.put<Armazem>(`armazens/${id}/estado`, { ativo }));
  }
}
