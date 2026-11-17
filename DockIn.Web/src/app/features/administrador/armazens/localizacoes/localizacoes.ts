import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { Armazem } from '../../../../models/armazem';
import { ErroApi, paraErroApi } from '../../../../models/erro-api';
import { Localizacao } from '../../../../models/localizacao';
import { Pagina } from '../../../../models/tipos-api';
import { LocalizacaoService } from '../../../../services/localizacao';
import { MensagemErro } from '../../../../shared/mensagem-erro/mensagem-erro';
import { FormularioLocalizacao } from './formulario-localizacao/formulario-localizacao';

const TAMANHO_PAGINA = 10;

// Localizações de um armazém (F003), abertas a partir do ecrã W-ADM-03.
// Colunas do protótipo: Localização, Tipo, Estado. Inativas continuam na lista, identificadas.
@Component({
  imports: [MensagemErro, FormularioLocalizacao],
  selector: 'app-localizacoes',
  templateUrl: './localizacoes.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Localizacoes implements OnInit {
  private readonly service = inject(LocalizacaoService);

  readonly armazem = input.required<Armazem>();
  readonly fechado = output<void>();

  protected readonly resultado = signal<Pagina<Localizacao> | null>(null);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aCarregar = signal(false);

  // Formulário aberto: null = fechado; { localizacao: null } = criar; { localizacao } = editar.
  protected readonly formulario = signal<{ localizacao: Localizacao | null } | null>(null);
  protected readonly sucesso = signal<string | null>(null);

  // Localização à espera de confirmação para inativar ou reativar.
  protected readonly confirmacao = signal<Localizacao | null>(null);
  protected readonly aAlterarEstado = signal(false);
  protected readonly erroEstado = signal<ErroApi | null>(null);

  // Armazém inativo não deixa criar nem alterar localizações (I062). A API também recusa.
  // Com um formulário ou uma confirmação aberta, as outras ações ficam desativadas.
  protected readonly bloqueado = computed(
    () => !this.armazem().ativo || this.formulario() !== null || this.confirmacao() !== null,
  );

  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    let qtdPaginas = 0;

    if (pagina != null) {
      qtdPaginas = Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina));
    }

    return qtdPaginas;
  });

  ngOnInit(): void {
    void this.irParaPagina(1);
  }

  protected abrirCriacao(): void {
    this.sucesso.set(null);
    this.formulario.set({ localizacao: null });
  }

  protected abrirEdicao(localizacao: Localizacao): void {
    this.sucesso.set(null);
    this.formulario.set({ localizacao });
  }

  protected fecharFormulario(): void {
    this.formulario.set(null);
  }

  // Chamado só depois de a API confirmar; volta a pedir a página para mostrar o estado real.
  protected async aposGuardar(localizacao: Localizacao): Promise<void> {
    const editada = this.formulario()?.localizacao != null;
    this.formulario.set(null);
    this.sucesso.set(`Localização ${localizacao.codigo} ${editada ? 'atualizada' : 'criada'}.`);
    await this.irParaPagina(this.resultado()?.numeroPagina ?? 1);
  }

  protected pedirAlteracaoEstado(localizacao: Localizacao): void {
    this.sucesso.set(null);
    this.erroEstado.set(null);
    this.confirmacao.set(localizacao);
  }

  protected cancelarAlteracaoEstado(): void {
    this.confirmacao.set(null);
  }

  // Inativar não apaga a localização nem o histórico: só muda o estado
  // (PUT /localizacoes/{id}/estado).
  protected async confirmarAlteracaoEstado(): Promise<void> {
    const localizacao = this.confirmacao();
    if (localizacao === null || this.aAlterarEstado()) {
      return;
    }

    this.erroEstado.set(null);
    this.aAlterarEstado.set(true);

    try {
      const alterada = await this.service.alterarEstadoLocalizacao(
        localizacao.localizacaoId,
        !localizacao.ativo,
      );
      this.confirmacao.set(null);
      this.sucesso.set(
        `Localização ${alterada.codigo} ${alterada.ativo ? 'reativada' : 'inativada'}.`,
      );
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
      this.resultado.set(
        await this.service.listarLocalizacoes({
          numeroPagina,
          tamanhoPagina: TAMANHO_PAGINA,
          armazemId: this.armazem().id,
        }),
      );
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }
}
