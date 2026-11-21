import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Licitacao, Proposta } from '../../../models/licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { LicitacoesService } from '../../../services/licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';
import { idLicitacaoValido } from './validacao-licitacao';

@Component({
  selector: 'app-detalhe-licitacao',
  imports: [FormsModule, RouterLink, DatePipe, MensagemErro, QuantidadeFormatada],
  templateUrl: './detalhe-licitacao.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DetalheLicitacao {
  private readonly service = inject(LicitacoesService);
  private readonly route = inject(ActivatedRoute);
  private geracao = 0;
  private id = '';
  protected justificacao = '';
  protected readonly licitacao = signal<Licitacao | null>(null);
  protected readonly propostas = signal<Pagina<Proposta> | null>(null);
  protected readonly selecionada = signal<Proposta | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly erroPropostas = signal<ErroApi | null>(null);
  protected readonly erroEncerramento = signal<ErroApi | null>(null);
  protected readonly aCarregar = signal(false);
  protected readonly aCarregarPropostas = signal(false);
  protected readonly aEncerrar = signal(false);
  protected readonly confirmacao = signal(false);
  protected readonly aviso = signal('');
  protected readonly sucesso = signal('');

  constructor() {
    inject(DestroyRef).onDestroy(() => this.geracao++);
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      // Uma resposta da rota anterior nunca pode substituir a licitação atual.
      this.geracao++;
      this.aEncerrar.set(false);
      this.id = params.get('id') ?? '';
      void this.carregar();
    });
  }

  protected async carregar(): Promise<void> {
    if (this.aEncerrar()) return;
    const geracao = ++this.geracao;
    this.licitacao.set(null);
    this.propostas.set(null);
    this.selecionada.set(null);
    this.confirmacao.set(false);
    this.justificacao = '';
    this.erro.set(null);
    this.erroPropostas.set(null);
    this.erroEncerramento.set(null);
    this.sucesso.set('');
    this.aviso.set('');
    this.aCarregarPropostas.set(false);
    this.aCarregar.set(false);
    if (!idLicitacaoValido(this.id)) {
      this.erro.set(new ErroApi(400, 'PEDIDO_INVALIDO', 'Indique um ID de licitação válido.'));
      return;
    }
    this.aCarregar.set(true);
    try {
      const licitacao = await this.service.consultar(this.id);
      if (geracao !== this.geracao) return;
      this.licitacao.set(licitacao);
      await this.carregarPropostas(1);
    } catch (erro) {
      if (geracao === this.geracao) this.erro.set(paraErroApi(erro));
    } finally {
      if (geracao === this.geracao) this.aCarregar.set(false);
    }
  }

  protected async carregarPropostas(numero: number): Promise<void> {
    const licitacao = this.licitacao();
    if (!licitacao || this.aCarregarPropostas()) return;
    const geracao = this.geracao;
    this.aCarregarPropostas.set(true);
    this.propostas.set(null);
    this.erroPropostas.set(null);
    try {
      const pagina = await this.service.propostas(licitacao.id, numero);
      if (geracao === this.geracao) this.propostas.set(pagina);
    } catch (erro) {
      if (geracao === this.geracao) this.erroPropostas.set(paraErroApi(erro));
    } finally {
      if (geracao === this.geracao) this.aCarregarPropostas.set(false);
    }
  }

  protected temSeguinte(): boolean {
    const pagina = this.propostas();
    return (
      !!pagina && Number(pagina.numeroPagina) * Number(pagina.tamanhoPagina) < Number(pagina.total)
    );
  }

  protected prepararEncerramento(): void {
    this.aviso.set('');
    this.erroEncerramento.set(null);
    if (this.licitacao()?.estado !== 'Aberto' || this.aEncerrar()) return;
    if (!this.justificacao.trim()) {
      this.aviso.set('Indique a justificação do encerramento.');
      return;
    }
    this.confirmacao.set(true);
  }

  protected async encerrar(): Promise<void> {
    const licitacao = this.licitacao();
    const proposta = this.selecionada();
    if (!licitacao || licitacao.estado !== 'Aberto' || !this.confirmacao() || this.aEncerrar())
      return;
    if (!this.justificacao.trim() || (proposta && proposta.licitacaoId !== licitacao.id)) {
      this.confirmacao.set(false);
      this.aviso.set('Confirme a justificação e selecione uma proposta desta licitação.');
      return;
    }
    const geracao = this.geracao;
    this.aEncerrar.set(true);
    try {
      const resultado = await this.service.encerrar(licitacao.id, {
        justificacao: this.justificacao.trim(),
        propostaSelecionadaId: proposta?.id ?? null,
      });
      if (geracao !== this.geracao) return;
      this.licitacao.set(resultado);
      this.confirmacao.set(false);
      this.selecionada.set(null);
      this.sucesso.set('Licitação encerrada. O stock não foi alterado.');
      await this.carregarPropostas(1);
    } catch (erro) {
      if (geracao !== this.geracao) return;
      this.confirmacao.set(false);
      this.erroEncerramento.set(paraErroApi(erro));
    } finally {
      if (geracao === this.geracao) this.aEncerrar.set(false);
    }
  }
}
