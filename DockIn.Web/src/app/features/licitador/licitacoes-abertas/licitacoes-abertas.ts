import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { LicitacaoAberta } from '../../../models/participacao-licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

const TAMANHO_PAGINA = 10;

// W-LIC-01 — Licitações abertas (F016). A API só devolve licitações no estado Aberto;
// o ecrã não filtra nem esconde nada por conta própria.
@Component({
  selector: 'app-licitacoes-abertas',
  imports: [DatePipe, RouterLink, MensagemErro, QuantidadeFormatada],
  templateUrl: './licitacoes-abertas.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LicitacoesAbertas {
  private readonly service = inject(ParticipacaoLicitacoesService);

  protected readonly resultado = signal<Pagina<LicitacaoAberta> | null>(null);
  protected readonly ocupado = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    return pagina ? Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina)) : 1;
  });

  constructor() {
    void this.irParaPagina(1);
  }

  protected async irParaPagina(numero: number): Promise<void> {
    if (this.ocupado()) return;
    this.erro.set(null);
    this.ocupado.set(true);
    try {
      this.resultado.set(
        await this.service.listarAbertas({ numeroPagina: numero, tamanhoPagina: TAMANHO_PAGINA }),
      );
    } catch (erro) {
      // O 401 é tratado pelo interceptor (volta ao login); aqui mostra-se o resto.
      this.resultado.set(null);
      this.erro.set(paraErroApi(erro));
    } finally {
      this.ocupado.set(false);
    }
  }
}
