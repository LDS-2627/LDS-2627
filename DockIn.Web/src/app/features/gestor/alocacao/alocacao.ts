import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AlocacaoStock, PedidoAlocacao } from '../../../models/alocacaoStock';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { ExistenciaPesquisa } from '../../../models/inventario';
import { Localizacao } from '../../../models/localizacao';
import { Pagina } from '../../../models/tipos-api';
import { LocalizacaoService } from '../../../services/localizacao';
import { StockService } from '../../../services/stockService';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import {
  ResultadoQuantidade,
  validarQuantidadeAlocacao,
} from '../../../shared/politica-quantidade';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';
import { Existencias } from '../existencias/existencias';

// Localizações de destino por página (a API aceita entre 1 e 100).
const TAMANHO_PAGINA_DESTINOS = 10;

export type PassoAlocacao = 'origem' | 'formulario' | 'concluido';

// Ecrã W-GS-03 (AlocacaoComponent no I010): alocação de stock pelo Gestor de Stock (F006).
// A origem é escolhida na pesquisa de existências; o destino entre as localizações ativas do
// armazém do lote. Não se calcula capacidade física. A Web não altera saldos localmente:
// as quantidades mostradas no fim são as devolvidas pela API.
@Component({
  imports: [Existencias, FormsModule, MensagemErro, QuantidadeFormatada],
  selector: 'app-alocacao',
  styleUrl: './alocacao.scss',
  templateUrl: './alocacao.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Alocacao {
  private readonly stockService = inject(StockService);
  private readonly localizacaoService = inject(LocalizacaoService);

  // Estado alterado pelo utilizador ou pela API.
  protected readonly origem = signal<ExistenciaPesquisa | null>(null);
  protected readonly destino = signal<Localizacao | null>(null);
  protected readonly quantidade = signal('');
  protected readonly resultado = signal<AlocacaoStock | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aCarregarDestinos = signal(false);
  protected readonly aEnviar = signal(false);

  // Página de destinos devolvida pela API; traz o número da página e o total.
  protected readonly paginaDestinos = signal<Pagina<Localizacao> | null>(null);

  // Estado deduzido: recalcula-se sozinho quando o anterior muda.
  protected readonly totalPaginasDestinos = computed(() => {
    const pagina = this.paginaDestinos();

    if (!pagina) {
      return 0;
    }

    return Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina));
  });

  protected readonly passo = computed<PassoAlocacao>(() => {
    if (this.resultado()) {
      return 'concluido';
    }
    return this.origem() ? 'formulario' : 'origem';
  });

  // A API já filtra por armazém e por localizações ativas; aqui retira-se a própria origem.
  // Por isso, a página onde está a origem mostra menos uma linha.
  protected readonly destinosValidos = computed(() => {
    const pagina = this.paginaDestinos();

    if (pagina === null) {
      return [];
    }

    return pagina.itens.filter((l) => this.eDestinoValido(l));
  });

  // Só não há destinos quando o armazém inteiro não tem outra localização ativa.
  protected readonly semDestinos = computed(() => {
    const pagina = this.paginaDestinos();
    return (
      pagina !== null && this.totalPaginasDestinos() <= 1 && this.destinosValidos().length === 0
    );
  });

  // null enquanto não houver nada escrito, para não mostrar um erro antes do tempo.
  protected readonly validacaoQuantidade = computed<ResultadoQuantidade | null>(() => {
    const origem = this.origem();
    const texto = this.quantidade();

    if (!origem || texto.trim() === '') {
      return null;
    }

    return validarQuantidadeAlocacao(texto, origem.unidade, origem.quantidade);
  });

  protected readonly podeAlocar = computed(
    () =>
      this.origem() !== null &&
      this.destino() !== null &&
      this.validacaoQuantidade()?.valida === true &&
      !this.aEnviar(),
  );

  // Um 409 indica que o stock mudou depois da consulta: os dados no ecrã já não servem.
  protected readonly conflito = computed(() => this.erro()?.status === 409);

  protected async selecionarOrigem(existencia: ExistenciaPesquisa): Promise<void> {
    this.limpar();
    this.origem.set(existencia);
    await this.irParaPaginaDestinos(1);
  }

  // Recebe o objeto inteiro: o destino escolhido mantém-se ao mudar de página.
  protected selecionarDestino(localizacao: Localizacao): void {
    if (!this.eDestinoValido(localizacao)) {
      return;
    }

    this.destino.set(localizacao);
  }

  protected async irParaPaginaDestinos(numeroPagina: number): Promise<void> {
    const origem = this.origem();

    if (!origem || this.aCarregarDestinos()) {
      return;
    }

    this.erro.set(null);
    this.aCarregarDestinos.set(true);

    try {
      const pagina = await this.localizacaoService.listarLocalizacoes({
        numeroPagina,
        tamanhoPagina: TAMANHO_PAGINA_DESTINOS,
        armazemId: origem.armazemId,
        ativa: true,
      });

      // Ignora a resposta se, entretanto, o utilizador escolheu outra origem.
      if (this.origem() === origem) {
        this.paginaDestinos.set(pagina);
      }
    } catch (erro) {
      if (this.origem() === origem) {
        this.erro.set(paraErroApi(erro));
      }
    } finally {
      this.aCarregarDestinos.set(false);
    }
  }

  protected async alocar(): Promise<void> {
    const origem = this.origem();
    const destino = this.destino();
    const validacao = this.validacaoQuantidade();

    if (!this.podeAlocar() || !origem || !destino || !validacao?.valida) {
      return;
    }

    const pedido: PedidoAlocacao = {
      loteId: origem.loteId,
      localizacaoOrigemId: origem.localizacaoId,
      localizacaoDestinoId: destino.localizacaoId,
      quantidade: validacao.quantidade,
    };

    this.erro.set(null);
    this.aEnviar.set(true);

    try {
      this.resultado.set(await this.stockService.alocar(pedido));
    } catch (erro) {
      // As escolhas mantêm-se para o utilizador poder corrigir; nada é alterado localmente.
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aEnviar.set(false);
    }
  }

  // Usado depois de um conflito, para trocar de origem e para começar uma nova alocação:
  // volta à pesquisa, que é feita de novo e mostra as quantidades atuais.
  protected recomecar(): void {
    this.limpar();
  }

  // As três regras da F006 para o destino; a API volta a verificá-las.
  private eDestinoValido(localizacao: Localizacao): boolean {
    const origem = this.origem();

    return (
      origem !== null &&
      localizacao.ativo &&
      localizacao.armazemId === origem.armazemId &&
      localizacao.localizacaoId !== origem.localizacaoId
    );
  }

  private limpar(): void {
    this.origem.set(null);
    this.paginaDestinos.set(null);
    this.destino.set(null);
    this.quantidade.set('');
    this.resultado.set(null);
    this.erro.set(null);
  }
}
