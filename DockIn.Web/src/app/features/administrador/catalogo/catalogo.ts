import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FiltroArtigos } from '../../../models/catalogo';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Artigo } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { CatalogoService } from '../../../services/catalogo';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';
import { FormularioArtigo } from './formulario-artigo/formulario-artigo';

const TAMANHO_PAGINA = 10;

// Valores da caixa "Estado": '' = todos, sem filtro.
type FiltroEstado = '' | 'ativos' | 'inativos';

// Ecrã W-ADM-06 — Catálogo de artigos (F004), só para o Administrador na Web.
// Os artigos desativados continuam na lista, identificados: desativar não apaga registos.
@Component({
  imports: [FormsModule, MensagemErro, QuantidadeFormatada, FormularioArtigo],
  selector: 'app-catalogo',
  styleUrl: './catalogo.scss',
  templateUrl: './catalogo.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Catalogo {
  private readonly service = inject(CatalogoService);

  protected pesquisa = '';
  protected estado: FiltroEstado = '';

  protected readonly resultado = signal<Pagina<Artigo> | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aCarregar = signal(false);

  // Formulário aberto: null = fechado; { artigo: null } = criar; { artigo } = editar.
  protected readonly formulario = signal<{ artigo: Artigo | null } | null>(null);
  protected readonly sucesso = signal<string | null>(null);

  // Artigo à espera de confirmação para desativar ou reativar.
  protected readonly confirmacao = signal<Artigo | null>(null);
  protected readonly aAlterarEstado = signal(false);
  protected readonly erroEstado = signal<ErroApi | null>(null);

  // Com um formulário ou uma confirmação aberta, as outras ações ficam desativadas.
  protected readonly ocupado = computed(
    () => this.formulario() !== null || this.confirmacao() !== null,
  );

  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    return pagina ? Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina)) : 0;
  });

  // Filtros da última consulta: mudar de página não usa o que entretanto se escreveu.
  private filtro: Omit<FiltroArtigos, 'numeroPagina' | 'tamanhoPagina'> = {};

  constructor() {
    void this.irParaPagina(1);
  }

  protected async consultar(): Promise<void> {
    this.filtro = {
      pesquisa: this.pesquisa,
      ativo: this.estado === '' ? undefined : this.estado === 'ativos',
    };
    await this.irParaPagina(1);
  }

  protected abrirCriacao(): void {
    this.sucesso.set(null);
    this.formulario.set({ artigo: null });
  }

  protected abrirEdicao(artigo: Artigo): void {
    this.sucesso.set(null);
    this.formulario.set({ artigo });
  }

  protected fecharFormulario(): void {
    this.formulario.set(null);
  }

  // Chamado só depois de a API confirmar; volta a pedir a página para mostrar o estado real.
  protected async aposGuardar(artigo: Artigo): Promise<void> {
    const editado = this.formulario()?.artigo != null;
    this.formulario.set(null);
    this.sucesso.set(`Artigo ${artigo.nome} ${editado ? 'atualizado' : 'criado'}.`);
    await this.recarregarPagina();
  }

  protected pedirAlteracaoEstado(artigo: Artigo): void {
    this.sucesso.set(null);
    this.erroEstado.set(null);
    this.confirmacao.set(artigo);
  }

  protected cancelarAlteracaoEstado(): void {
    this.confirmacao.set(null);
  }

  // Desativar não apaga o artigo nem os registos: só muda o estado.
  protected async confirmarAlteracaoEstado(): Promise<void> {
    const artigo = this.confirmacao();
    if (artigo === null || this.aAlterarEstado()) {
      return;
    }

    this.erroEstado.set(null);
    this.aAlterarEstado.set(true);

    try {
      const alterado = await this.service.alterarEstadoArtigo(artigo.id, !artigo.ativo);
      this.confirmacao.set(null);
      this.sucesso.set(`Artigo ${alterado.nome} ${alterado.ativo ? 'reativado' : 'desativado'}.`);
    } catch (erro) {
      // A confirmação fica aberta: o utilizador decide se tenta outra vez ou cancela.
      this.erroEstado.set(paraErroApi(erro));
      return;
    } finally {
      this.aAlterarEstado.set(false);
    }

    await this.recarregarPagina();
  }

  protected async irParaPagina(numeroPagina: number): Promise<void> {
    if (this.aCarregar()) {
      return;
    }

    this.erro.set(null);
    this.aCarregar.set(true);

    try {
      this.resultado.set(
        await this.service.listarArtigos({
          ...this.filtro,
          numeroPagina,
          tamanhoPagina: TAMANHO_PAGINA,
        }),
      );
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }

  private recarregarPagina(): Promise<void> {
    return this.irParaPagina(this.resultado()?.numeroPagina ?? 1);
  }
}
