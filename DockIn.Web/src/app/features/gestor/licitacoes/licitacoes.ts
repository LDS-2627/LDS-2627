import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Artigo } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { LicitacoesService } from '../../../services/licitacoes';
import { StockService } from '../../../services/stockService';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { LicitacoesAbertasGestor } from './licitacoes-abertas-gestor';
import { idLicitacaoValido, validarCriacao } from './validacao-licitacao';

@Component({
  selector: 'app-licitacoes',
  imports: [FormsModule, MensagemErro, LicitacoesAbertasGestor],
  templateUrl: './licitacoes.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Licitacoes {
  private readonly service = inject(LicitacoesService);
  private readonly stock = inject(StockService);
  private readonly router = inject(Router);
  protected id = '';
  protected pesquisa = '';
  protected quantidade = '';
  protected prazo = '';
  protected readonly artigo = signal<Artigo | null>(null);
  protected readonly pagina = signal<Pagina<Artigo> | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly erroPesquisa = signal<ErroApi | null>(null);
  protected readonly aviso = signal('');
  protected readonly avisoId = signal('');
  protected readonly aCriar = signal(false);
  protected readonly aPesquisar = signal(false);
  private filtro = '';

  protected consultar(): void {
    const id = this.id.trim();
    this.avisoId.set(idLicitacaoValido(id) ? '' : 'Indique um ID de licitação válido.');
    if (!this.avisoId()) void this.router.navigate(['/gestor/licitacoes', id]);
  }

  protected async pesquisar(): Promise<void> {
    this.filtro = this.pesquisa.trim();
    await this.pesquisarPagina(1);
  }

  protected async pesquisarPagina(numero: number): Promise<void> {
    if (this.aPesquisar()) return;
    this.aPesquisar.set(true);
    this.erroPesquisa.set(null);
    this.pagina.set(null);
    try {
      this.pagina.set(await this.stock.pesquisarArtigos(numero, 10, this.filtro));
    } catch (erro) {
      this.erroPesquisa.set(paraErroApi(erro));
    } finally {
      this.aPesquisar.set(false);
    }
  }

  protected temSeguinte(): boolean {
    const pagina = this.pagina();
    return (
      !!pagina && Number(pagina.numeroPagina) * Number(pagina.tamanhoPagina) < Number(pagina.total)
    );
  }

  protected async criar(): Promise<void> {
    if (this.aCriar()) return;
    const validacao = validarCriacao(this.artigo(), this.quantidade, this.prazo);
    this.aviso.set(validacao.erro ?? '');
    this.erro.set(null);
    if (!validacao.pedido) return;
    this.aCriar.set(true);
    try {
      const licitacao = await this.service.criar(validacao.pedido);
      await this.router.navigate(['/gestor/licitacoes', licitacao.id]);
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCriar.set(false);
    }
  }
}
