import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Artigo } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { StockService } from '../../../services/stockService';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

const TAMANHO_PAGINA = 10;

// Pesquisa de artigos do Gestor (F011, RF-F011-01): procura só no nome do artigo.
@Component({
  imports: [FormsModule, MensagemErro, QuantidadeFormatada],
  selector: 'app-artigos',
  styleUrl: './artigos.scss',
  templateUrl: './artigos.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Artigos {
  private readonly service = inject(StockService);

  protected pesquisa = '';

  protected readonly resultado = signal<Pagina<Artigo> | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aCarregar = signal(false);

  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    let qtdPaginas = 0;

    if (pagina != null) {
      qtdPaginas = Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina));
    }

    return qtdPaginas;
  });

  // Termo da última pesquisa: mudar de página não usa o que entretanto se escreveu na caixa.
  private termo = '';

  constructor() {
    void this.irParaPagina(1);
  }

  protected async consultar(): Promise<void> {
    this.termo = this.pesquisa.trim();
    await this.irParaPagina(1);
  }

  protected async irParaPagina(numeroPagina: number): Promise<void> {
    if (this.aCarregar()) {
      return;
    }

    this.erro.set(null);
    this.aCarregar.set(true);

    try {
      this.resultado.set(
        await this.service.pesquisarArtigos(numeroPagina, TAMANHO_PAGINA, this.termo),
      );
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }
}
