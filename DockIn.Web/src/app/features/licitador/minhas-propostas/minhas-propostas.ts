import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import {
  MinhaProposta,
  ResultadoProposta,
  resultadoProposta,
} from '../../../models/participacao-licitacoes';
import { Id, Pagina } from '../../../models/tipos-api';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { ValorFormatado } from '../../../shared/valor-formatado';

const TAMANHO_PAGINA = 10;

export interface LinhaProposta {
  proposta: MinhaProposta;
  resultado: ResultadoProposta;
}

// W-LIC-04 — As minhas propostas e resultados (F017, F019). A API só devolve as propostas
// do próprio Licitador; o ecrã não pede nem mostra dados de outros participantes.
@Component({
  selector: 'app-minhas-propostas',
  imports: [DatePipe, MensagemErro, ValorFormatado],
  templateUrl: './minhas-propostas.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MinhasPropostas {
  private readonly service = inject(ParticipacaoLicitacoesService);

  protected readonly pagina = signal<Pagina<MinhaProposta> | null>(null);
  protected readonly linhas = signal<LinhaProposta[]>([]);
  protected readonly aCarregar = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly totalPaginas = computed(() => {
    const pagina = this.pagina();
    return pagina ? Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina)) : 1;
  });

  constructor() {
    void this.irParaPagina(1);
  }

  protected async irParaPagina(numero: number): Promise<void> {
    if (this.aCarregar()) return;
    this.erro.set(null);
    this.aCarregar.set(true);
    try {
      const pagina = await this.service.listarMinhasPropostas({
        numeroPagina: numero,
        tamanhoPagina: TAMANHO_PAGINA,
      });
      const encerradas = await this.licitacoesEncerradas(pagina.itens);
      this.linhas.set(
        pagina.itens.map((proposta) => ({
          proposta,
          resultado: resultadoProposta(proposta, encerradas.has(proposta.licitacaoId)),
        })),
      );
      this.pagina.set(pagina);
    } catch (erro) {
      // O 401 é tratado pelo interceptor (volta ao login); aqui mostra-se o resto.
      this.pagina.set(null);
      this.linhas.set([]);
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }

  // Consulta a participação só das licitações desta página (no máximo 10 pedidos).
  // A API responde 404 enquanto a licitação não está encerrada.
  private async licitacoesEncerradas(propostas: MinhaProposta[]): Promise<Set<Id>> {
    const ids = [...new Set(propostas.map((proposta) => proposta.licitacaoId))];
    const estados = await Promise.all(ids.map((id) => this.estaEncerrada(id)));
    return new Set(ids.filter((_id, i) => estados[i]));
  }

  private async estaEncerrada(licitacaoId: Id): Promise<boolean> {
    try {
      await this.service.obterParticipacao(licitacaoId);
      return true;
    } catch (erro) {
      const erroApi = paraErroApi(erro);
      if (erroApi.status === 404) return false;
      throw erroApi;
    }
  }
}
