import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ContaUtilizador,
  CriarUtilizador,
  DadosUtilizador,
  PerfilConta,
} from '../models/conta-utilizador';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// I063 / F001 — administração de contas através dos contratos existentes da API.
@Service()
export class UtilizadoresService {
  private readonly api = inject(ApiClient);

  listar(
    numeroPagina: number,
    tamanhoPagina: number,
    pesquisa: string,
    ativo?: boolean,
  ): Promise<Pagina<ContaUtilizador>> {
    return firstValueFrom(
      this.api.get<Pagina<ContaUtilizador>>('utilizadores', {
        numeroPagina,
        tamanhoPagina,
        pesquisa,
        ...(ativo === undefined ? {} : { ativo }),
      }),
    );
  }

  obter(id: Id): Promise<ContaUtilizador> {
    return firstValueFrom(this.api.get<ContaUtilizador>(`utilizadores/${id}`));
  }

  criar(dados: CriarUtilizador): Promise<ContaUtilizador> {
    return firstValueFrom(this.api.post<ContaUtilizador>('utilizadores', dados));
  }

  editar(id: Id, dados: DadosUtilizador): Promise<ContaUtilizador> {
    return firstValueFrom(this.api.put<ContaUtilizador>(`utilizadores/${id}`, dados));
  }

  alterarPerfil(id: Id, perfil: PerfilConta): Promise<ContaUtilizador> {
    return firstValueFrom(this.api.put<ContaUtilizador>(`utilizadores/${id}/perfil`, { perfil }));
  }

  alterarEstado(id: Id, ativo: boolean): Promise<ContaUtilizador> {
    return firstValueFrom(this.api.put<ContaUtilizador>(`utilizadores/${id}/estado`, { ativo }));
  }
}
