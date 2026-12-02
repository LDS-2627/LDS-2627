import { computed, signal } from '@angular/core';
import { ErroApi, paraErroApi } from '../models/erro-api';
import { Pagina } from '../models/tipos-api';

const TAMANHO_PAGINA = 10;
const PRIMEIRA_PAGINA = 1;

type ObterPagina<P> = (numeroPagina: number, tamanhoPagina: number, pesquisa: string) => Promise<P>;

// Estado de uma consulta com pesquisa e paginação feitas pela API.
export class ConsultaPaginada<P extends Pagina<unknown>> {
  private readonly _resultado = signal<P | null>(null);
  private readonly _erro = signal<ErroApi | null>(null);
  private readonly _aCarregar = signal(false);

  readonly resultado = this._resultado.asReadonly();
  readonly erro = this._erro.asReadonly();
  readonly aCarregar = this._aCarregar.asReadonly();

  readonly totalPaginas = computed(() => {
    const pagina = this._resultado();
    return pagina ? Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina)) : 0;
  });

  // Termo da última pesquisa: mudar de página não usa o que entretanto se escreveu na caixa.
  private termo = '';

  constructor(private readonly obterPagina: ObterPagina<P>) {}

  async pesquisar(pesquisa: string): Promise<void> {
    if (this._aCarregar()) {
      return;
    }

    this.termo = pesquisa.trim();
    await this.irParaPagina(PRIMEIRA_PAGINA);
  }

  async irParaPagina(numeroPagina: number): Promise<void> {
    if (this._aCarregar()) {
      return;
    }

    this._erro.set(null);
    this._aCarregar.set(true);

    try {
      this._resultado.set(await this.obterPaginaComItens(numeroPagina));
    } catch (erro) {
      // Dados antigos ao lado de um erro podiam ser lidos como atuais.
      this._resultado.set(null);
      this._erro.set(paraErroApi(erro));
    } finally {
      this._aCarregar.set(false);
    }
  }

  // Se os registos da página entretanto desapareceram, volta à primeira.
  private async obterPaginaComItens(numeroPagina: number): Promise<P> {
    const pagina = await this.obterPagina(numeroPagina, TAMANHO_PAGINA, this.termo);
    const ficouVazia = pagina.itens.length === 0 && numeroPagina > PRIMEIRA_PAGINA;

    return ficouVazia ? this.obterPagina(PRIMEIRA_PAGINA, TAMANHO_PAGINA, this.termo) : pagina;
  }
}
