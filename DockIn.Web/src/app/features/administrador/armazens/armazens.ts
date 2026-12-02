import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Armazem, FiltroArmazens } from '../../../models/armazem';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Pagina } from '../../../models/tipos-api';
import { ArmazemService } from '../../../services/armazem';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { FormularioArmazem } from './formulario-armazem/formulario-armazem';
import { Ligacoes } from './ligacoes/ligacoes';
import { Localizacoes } from './localizacoes/localizacoes';

const TAMANHO_PAGINA = 10;

// Valores da caixa "Estado": '' = todos, sem filtro.
type FiltroEstado = '' | 'ativos' | 'inativos';

// Ecrã W-ADM-03 — Armazéns e localizações (protótipo de baixa fidelidade m2 v01, secção 3.2).
// I060 trata os armazéns (F002); as localizações entram na I062 (F003).
// Inativos continuam na lista, identificados: inativar não apaga o armazém.
@Component({
  imports: [FormsModule, MensagemErro, FormularioArmazem, Localizacoes, Ligacoes],
  selector: 'app-armazens',
  styleUrl: './armazens.scss',
  templateUrl: './armazens.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Armazens {
  private readonly service = inject(ArmazemService);

  protected pesquisa = '';
  protected estado: FiltroEstado = '';

  protected readonly resultado = signal<Pagina<Armazem> | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aCarregar = signal(false);

  // Formulário aberto: null = fechado; { armazem: null } = criar; { armazem } = editar.
  protected readonly formulario = signal<{ armazem: Armazem | null } | null>(null);
  protected readonly sucesso = signal<string | null>(null);

  // Armazém à espera de confirmação para inativar ou reativar.
  protected readonly confirmacao = signal<Armazem | null>(null);
  protected readonly aAlterarEstado = signal(false);
  protected readonly erroEstado = signal<ErroApi | null>(null);

  // Armazém cujas localizações estão abertas (I062); null = nenhum.
  protected readonly armazemLocalizacoes = signal<Armazem | null>(null);
  // Armazém cujas ligações estão abertas (I062, W-ADM-05); null = nenhum.
  protected readonly armazemLigacoes = signal<Armazem | null>(null);

  // Com um formulário, uma confirmação, as localizações ou as ligações abertas,
  // as outras ações ficam desativadas.
  protected readonly ocupado = computed(
    () =>
      this.formulario() !== null ||
      this.confirmacao() !== null ||
      this.armazemLocalizacoes() !== null ||
      this.armazemLigacoes() !== null,
  );

  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    let qtdPaginas = 0;

    if (pagina != null) {
      qtdPaginas = ultimaPagina(pagina);
    }

    return qtdPaginas;
  });

  // Filtros da última consulta: mudar de página não usa o que entretanto se escreveu.
  private filtro: Omit<FiltroArmazens, 'numeroPagina' | 'tamanhoPagina'> = {};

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
    this.formulario.set({ armazem: null });
  }

  protected abrirEdicao(armazem: Armazem): void {
    this.sucesso.set(null);
    this.formulario.set({ armazem });
  }

  protected abrirLocalizacoes(armazem: Armazem): void {
    this.sucesso.set(null);
    this.armazemLocalizacoes.set(armazem);
  }

  protected fecharLocalizacoes(): void {
    this.armazemLocalizacoes.set(null);
  }

  protected abrirLigacoes(armazem: Armazem): void {
    this.sucesso.set(null);
    this.armazemLigacoes.set(armazem);
  }

  protected fecharLigacoes(): void {
    this.armazemLigacoes.set(null);
  }

  protected fecharFormulario(): void {
    this.formulario.set(null);
  }

  // Chamado só depois de a API confirmar; volta a pedir a página para mostrar o estado real.
  protected async aposGuardar(armazem: Armazem): Promise<void> {
    const editado = this.formulario()?.armazem != null;
    this.formulario.set(null);
    this.sucesso.set(`Armazém ${armazem.nome} ${editado ? 'atualizado' : 'criado'}.`);
    await this.irParaPagina(this.resultado()?.numeroPagina ?? 1);
  }

  protected pedirAlteracaoEstado(armazem: Armazem): void {
    this.sucesso.set(null);
    this.erroEstado.set(null);
    this.confirmacao.set(armazem);
  }

  protected cancelarAlteracaoEstado(): void {
    this.confirmacao.set(null);
  }

  // Inativar não apaga o armazém nem o histórico: só muda o estado (PUT /armazens/{id}/estado).
  protected async confirmarAlteracaoEstado(): Promise<void> {
    const armazem = this.confirmacao();
    if (armazem === null || this.aAlterarEstado()) {
      return;
    }

    this.erroEstado.set(null);
    this.aAlterarEstado.set(true);

    try {
      const alterado = await this.service.alterarEstadoArmazem(armazem.id, !armazem.ativo);
      this.confirmacao.set(null);
      this.sucesso.set(`Armazém ${alterado.nome} ${alterado.ativo ? 'reativado' : 'inativado'}.`);
    } catch (erro) {
      // A confirmação fica aberta: o utilizador decide se tenta outra vez ou cancela.
      this.erroEstado.set(paraErroApi(erro));
      return;
    } finally {
      this.aAlterarEstado.set(false);
    }

    await this.irParaPagina(this.resultado()?.numeroPagina ?? 1);
  }

  protected async irParaPagina(numeroPagina: number): Promise<void> {
    if (this.aCarregar()) {
      return;
    }

    this.erro.set(null);
    this.aCarregar.set(true);

    try {
      let pagina = await this.listar(numeroPagina);

      // Depois de inativar ou editar, o armazém pode deixar de corresponder ao filtro e a
      // página pedida deixar de existir. Nesse caso mostra-se a última página que existe.
      const ultima = ultimaPagina(pagina);
      if (pagina.itens.length === 0 && numeroPagina > ultima) {
        pagina = await this.listar(ultima);
      }

      this.resultado.set(pagina);
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }

  private listar(numeroPagina: number): Promise<Pagina<Armazem>> {
    return this.service.listarArmazens({
      ...this.filtro,
      numeroPagina,
      tamanhoPagina: TAMANHO_PAGINA,
    });
  }
}

// Número da última página com o total indicado pela API; pelo menos 1, mesmo sem registos.
function ultimaPagina(pagina: Pagina<Armazem>): number {
  return Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina));
}
