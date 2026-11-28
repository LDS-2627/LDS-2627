import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import {
  LicitacaoAberta,
  MinhaProposta,
  prazoTerminado,
} from '../../../models/participacao-licitacoes';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';
import { RELOGIO } from '../../../shared/relogio';
import { ValorFormatado } from '../../../shared/valor-formatado';
import { erroPrazo, erroValor, normalizarValor } from './validacao-proposta';

const PRAZO_TERMINADO = 'O prazo de submissão terminou. Já não é possível apresentar propostas.';

// W-LIC-03 — Apresentar proposta (F017). Uma proposta submetida não se edita nem se retira.
@Component({
  selector: 'app-apresentar-proposta',
  imports: [DatePipe, FormsModule, RouterLink, MensagemErro, QuantidadeFormatada, ValorFormatado],
  templateUrl: './apresentar-proposta.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApresentarProposta {
  private readonly service = inject(ParticipacaoLicitacoesService);
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  protected valorTotal = '';
  protected prazoEntrega = '';
  protected readonly licitacao = signal<LicitacaoAberta | null>(null);
  protected readonly aCarregar = signal(false);
  protected readonly aSubmeter = signal(false);
  protected readonly validar = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  // Motivo pelo qual já não se pode submeter (licitação encerrada, prazo, resposta perdida).
  protected readonly bloqueio = signal('');
  protected readonly submetida = signal<MinhaProposta | null>(null);
  protected readonly formularioAtivo = computed(
    () => this.licitacao() !== null && !this.bloqueio() && !this.submetida(),
  );

  constructor() {
    void this.carregar();
  }

  protected erroValor(): string | null {
    return erroValor(this.valorTotal);
  }

  protected erroPrazo(): string | null {
    return erroPrazo(this.prazoEntrega);
  }

  protected async submeter(): Promise<void> {
    const licitacao = this.licitacao();
    if (!licitacao || !this.formularioAtivo() || this.aSubmeter()) return;

    this.validar.set(true);
    this.erro.set(null);
    if (this.erroValor() || this.erroPrazo()) return;
    if (prazoTerminado(licitacao.prazoSubmissao, RELOGIO.agora())) {
      this.bloqueio.set(PRAZO_TERMINADO);
      return;
    }

    this.aSubmeter.set(true);
    try {
      // Um único pedido: se falhar, não se repete automaticamente.
      this.submetida.set(
        await this.service.submeterProposta(this.id, {
          valorTotal: normalizarValor(this.valorTotal),
          prazoEntregaDias: Number(this.prazoEntrega.trim()),
        }),
      );
    } catch (erro) {
      this.tratarErroSubmissao(paraErroApi(erro));
    } finally {
      this.aSubmeter.set(false);
    }
  }

  private async carregar(): Promise<void> {
    this.aCarregar.set(true);
    try {
      const licitacao = await this.service.obterAberta(this.id);
      this.licitacao.set(licitacao);
      if (prazoTerminado(licitacao.prazoSubmissao, RELOGIO.agora())) {
        this.bloqueio.set(PRAZO_TERMINADO);
      }
    } catch (erro) {
      const erroApi = paraErroApi(erro);
      if (erroApi.status === 404) {
        this.bloqueio.set('A licitação não existe ou já foi encerrada.');
      } else {
        this.erro.set(erroApi);
      }
    } finally {
      this.aCarregar.set(false);
    }
  }

  // 401 é tratado pelo interceptor (volta ao login). 400 e 403 deixam o formulário como está.
  private tratarErroSubmissao(erro: ErroApi): void {
    if (erro.codigo === 'LICITACAO_ENCERRADA' || erro.status === 404) {
      this.bloqueio.set('A licitação foi encerrada. Já não é possível apresentar propostas.');
    } else if (erro.codigo === 'PRAZO_TERMINADO') {
      this.bloqueio.set(PRAZO_TERMINADO);
    } else if (erro.status === 0 || erro.status >= 500) {
      // Sem resposta não se sabe se a proposta ficou registada: não se reenvia às cegas.
      this.bloqueio.set(
        'Não foi possível confirmar se a proposta foi registada. ' +
          'Consulte as suas propostas antes de voltar a submeter.',
      );
    } else {
      this.erro.set(erro);
    }
  }
}
