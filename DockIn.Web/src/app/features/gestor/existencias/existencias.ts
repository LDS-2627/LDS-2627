import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { ExistenciaPesquisa, LocalizacaoExistencias } from '../../../models/inventario';
import { Pagina, Quantidade } from '../../../models/tipos-api';
import { StockService } from '../../../services/stockService';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

const TAMANHO_PAGINA = 10;

// Ecrã W-GS-01 (ExistenciasComponent no I010): pesquisa de existências por artigo, lote ou
// localização (F011) e consulta das existências de uma localização (F005).
@Component({
  imports: [FormsModule, MensagemErro, QuantidadeFormatada],
  selector: 'app-existencias',
  styleUrl: './existencias.scss',
  templateUrl: './existencias.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Existencias {
  private readonly stockService = inject(StockService);

  protected pesquisa = '';

  //para reutilizar componente nas alocações
  readonly mostrarTitulo = input(true);
  readonly selecionarOrigem = input(false);
  readonly origemEscolhida = output<ExistenciaPesquisa>();

  protected readonly resultado = signal<Pagina<ExistenciaPesquisa> | null>(null);
  // Localização aberta (F005); enquanto existir, o ecrã mostra-a em vez da pesquisa.
  protected readonly localizacao = signal<LocalizacaoExistencias | null>(null);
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

  // Abre já com a primeira página de existências (pesquisa vazia = sem filtro).
  constructor() {
    void this.irParaPagina(1);
  }

  protected async consultar(): Promise<void> {
    this.termo = this.pesquisa.trim();
    this.localizacao.set(null);
    await this.irParaPagina(1);
  }

  protected async irParaPagina(numeroPagina: number): Promise<void> {
    await this.carregar(async () => {
      this.resultado.set(
        await this.stockService.pesquisarExistencias(numeroPagina, TAMANHO_PAGINA, this.termo),
      );
    });
  }

  protected async abrirLocalizacao(e: ExistenciaPesquisa): Promise<void> {
    await this.carregar(async () => {
      this.localizacao.set(await this.stockService.consultarLocalizacao(e.localizacaoId));
    });
  }

  protected fecharLocalizacao(): void {
    this.localizacao.set(null);
  }

  // Existe registo mas a quantidade é zero ("0" ou "0.000"); compara o texto, sem converter para number.
  protected quantidadeZero(quantidade: Quantidade): boolean {
    return /^0+(\.0+)?$/.test(quantidade);
  }

  private async carregar(pedido: () => Promise<void>): Promise<void> {
    if (this.aCarregar()) {
      return;
    }

    this.erro.set(null);
    this.aCarregar.set(true);

    try {
      await pedido();
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }
}
