import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  LicitacaoAberta,
  MinhaProposta,
  NovaProposta,
  PaginaPedida,
  Participacao,
} from '../models/participacao-licitacoes';
import { Id, Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';

// Pedidos do Licitador na Web (F016, F017, F019). Esconder opções no ecrã não é autorização:
// quem recusa outro perfil ou plataforma é a API (403).
@Service()
export class ParticipacaoLicitacoesService {
  private readonly api = inject(ApiClient);

  // F016 — GET /licitacoes-abertas. A API só devolve licitações no estado Aberto.
  listarAbertas(pagina: PaginaPedida): Promise<Pagina<LicitacaoAberta>> {
    return firstValueFrom(
      this.api.get<Pagina<LicitacaoAberta>>('licitacoes-abertas', { ...pagina }),
    );
  }

  // F016 — GET /licitacoes-abertas/{id}. Devolve 404 se a licitação já estiver encerrada.
  obterAberta(id: Id): Promise<LicitacaoAberta> {
    return firstValueFrom(
      this.api.get<LicitacaoAberta>(`licitacoes-abertas/${encodeURIComponent(id)}`),
    );
  }

  // F017 — POST /licitacoes/{id}/propostas. Não é idempotente: uma falha sem resposta
  // não se repete automaticamente (409 LICITACAO_ENCERRADA ou PRAZO_TERMINADO no fecho).
  submeterProposta(licitacaoId: Id, proposta: NovaProposta): Promise<MinhaProposta> {
    return firstValueFrom(
      this.api.post<MinhaProposta>(
        `licitacoes/${encodeURIComponent(licitacaoId)}/propostas`,
        proposta,
      ),
    );
  }

  // F017 — GET /minhas-propostas. Só as propostas do Licitador autenticado.
  listarMinhasPropostas(pagina: PaginaPedida): Promise<Pagina<MinhaProposta>> {
    return firstValueFrom(this.api.get<Pagina<MinhaProposta>>('minhas-propostas', { ...pagina }));
  }

  // F019 — GET /minhas-participacoes. Resultado das licitações em que o Licitador participou.
  listarMinhasParticipacoes(pagina: PaginaPedida): Promise<Pagina<Participacao>> {
    return firstValueFrom(
      this.api.get<Pagina<Participacao>>('minhas-participacoes', { ...pagina }),
    );
  }

  // F019 — GET /minhas-participacoes/{id}. A API só devolve licitações encerradas em que o
  // Licitador participou; para uma licitação ainda aberta responde 404.
  obterParticipacao(licitacaoId: Id): Promise<Participacao> {
    return firstValueFrom(
      this.api.get<Participacao>(`minhas-participacoes/${encodeURIComponent(licitacaoId)}`),
    );
  }
}
