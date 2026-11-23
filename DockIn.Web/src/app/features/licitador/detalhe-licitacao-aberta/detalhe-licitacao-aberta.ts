import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { LicitacaoAberta, prazoTerminado } from '../../../models/participacao-licitacoes';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

// Relógio do ecrã; os testes substituem-no para controlar o instante atual.
export const RELOGIO = { agora: (): Date => new Date() };

// W-LIC-02 — Licitação, detalhe (F016). Mostra só os dados públicos da licitação aberta:
// as propostas de outros licitadores não são pedidas nem mostradas.
@Component({
  selector: 'app-detalhe-licitacao-aberta',
  imports: [DatePipe, RouterLink, MensagemErro, QuantidadeFormatada],
  templateUrl: './detalhe-licitacao-aberta.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalheLicitacaoAberta {
  private readonly service = inject(ParticipacaoLicitacoesService);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  protected readonly licitacao = signal<LicitacaoAberta | null>(null);
  protected readonly aCarregar = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly naoEncontrada = signal(false);
  protected readonly prazoTerminado = computed(() => {
    const licitacao = this.licitacao();
    return licitacao ? prazoTerminado(licitacao.prazoSubmissao, RELOGIO.agora()) : false;
  });

  constructor() {
    void this.carregar();
  }

  private async carregar(): Promise<void> {
    this.aCarregar.set(true);
    try {
      this.licitacao.set(await this.service.obterAberta(this.id));
    } catch (erro) {
      const erroApi = paraErroApi(erro);
      // A API devolve 404 tanto para uma licitação inexistente como para uma já encerrada.
      if (erroApi.status === 404) {
        this.naoEncontrada.set(true);
      } else {
        this.erro.set(erroApi);
      }
    } finally {
      this.aCarregar.set(false);
    }
  }
}
