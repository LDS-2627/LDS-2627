import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Licitacao } from '../../../models/licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { LicitacoesService } from '../../../services/licitacoes';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

// Licitações abertas do Gestor de Stock (F015–F018): ponto de partida para ver propostas e encerrar,
// sem ter de saber o ID de cor. A API só devolve licitações no estado Aberto.
@Component({
  selector: 'app-licitacoes-abertas-gestor',
  imports: [DatePipe, RouterLink, MensagemErro, QuantidadeFormatada],
  templateUrl: './licitacoes-abertas-gestor.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LicitacoesAbertasGestor {
  private readonly service = inject(LicitacoesService);

  protected readonly resultado = signal<Pagina<Licitacao> | null>(null);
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
      this.resultado.set(await this.service.abertas(numero));
    } catch (erro) {
      // Dados antigos ao lado de um erro podiam ser lidos como atuais.
      this.resultado.set(null);
      this.erro.set(paraErroApi(erro));
    } finally {
      this.ocupado.set(false);
    }
  }
}
