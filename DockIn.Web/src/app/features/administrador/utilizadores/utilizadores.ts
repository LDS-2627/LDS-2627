import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router } from '@angular/router';
import { ContaUtilizador, PerfilConta } from '../../../models/conta-utilizador';
import { ErroApi, paraErroApi } from '../../../models/erro-api';
import { Pagina } from '../../../models/tipos-api';
import { AuthService } from '../../../services/auth';
import { UtilizadoresService } from '../../../services/utilizadores';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';

@Component({
  selector: 'app-utilizadores',
  imports: [FormsModule, MensagemErro],
  templateUrl: './utilizadores.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Utilizadores {
  private readonly service = inject(UtilizadoresService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly perfis: { valor: PerfilConta; nome: string }[] = [
    { valor: 'Administrador', nome: 'Administrador' },
    { valor: 'GestorStock', nome: 'Gestor de Stock' },
    { valor: 'Operador', nome: 'Operador' },
    { valor: 'Licitador', nome: 'Licitador' },
  ];
  protected pesquisa = '';
  protected estado = '';
  protected nome = '';
  protected email = '';
  protected palavraPasse = '';
  protected perfil: PerfilConta = 'Operador';
  protected readonly resultado = signal<Pagina<ContaUtilizador> | null>(null);
  protected readonly selecionado = signal<ContaUtilizador | null>(null);
  protected readonly modo = signal<'lista' | 'criar' | 'editar'>('lista');
  protected readonly ocupado = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly sucesso = signal('');
  protected readonly confirmarEstado = signal(false);
  protected readonly totalPaginas = computed(() => {
    const pagina = this.resultado();
    return pagina ? Math.max(1, Math.ceil(Number(pagina.total) / pagina.tamanhoPagina)) : 1;
  });
  private termo = '';
  private filtroAtivo: boolean | undefined;

  constructor() {
    void this.irParaPagina(1);
  }

  protected nomePerfil(perfil: PerfilConta): string {
    return this.perfis.find((item) => item.valor === perfil)?.nome ?? perfil;
  }

  protected async consultar(): Promise<void> {
    if (this.ocupado()) return;
    this.termo = this.pesquisa.trim();
    this.filtroAtivo = this.estado === '' ? undefined : this.estado === 'ativo';
    await this.irParaPagina(1);
  }

  protected async irParaPagina(numero: number): Promise<void> {
    if (this.ocupado()) return;
    this.erro.set(null);
    this.ocupado.set(true);
    try {
      await this.carregarLista(numero);
    } catch (erro) {
      this.resultado.set(null);
      this.erro.set(paraErroApi(erro));
    } finally {
      this.ocupado.set(false);
    }
  }

  private async carregarLista(numero: number): Promise<void> {
    const pagina = await this.service.listar(numero, 10, this.termo, this.filtroAtivo);
    // Uma alteração de estado pode retirar o último registo da página filtrada.
    if (pagina.itens.length === 0 && numero > 1) {
      await this.carregarLista(Math.max(1, Math.ceil(Number(pagina.total) / 10)));
      return;
    }
    this.resultado.set(pagina);
  }

  protected novo(): void {
    if (this.ocupado()) return;
    this.limparFormulario();
    this.erro.set(null);
    this.sucesso.set('');
    this.modo.set('criar');
  }

  protected async abrir(conta: ContaUtilizador): Promise<void> {
    if (this.ocupado()) return;
    this.erro.set(null);
    this.sucesso.set('');
    this.ocupado.set(true);
    try {
      const atual = await this.service.obter(conta.id);
      this.limparFormulario();
      this.preencher(atual);
      this.modo.set('editar');
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.ocupado.set(false);
    }
  }

  protected fechar(): void {
    if (this.ocupado()) return;
    this.limparFormulario();
    this.erro.set(null);
    this.modo.set('lista');
  }

  protected async guardar(form: NgForm): Promise<void> {
    if (this.ocupado()) return;
    this.erro.set(null);
    this.sucesso.set('');
    if (
      form.invalid ||
      !this.nome.trim() ||
      !this.email.trim() ||
      (this.modo() === 'criar' && !this.palavraPasse.trim())
    ) {
      form.control.markAllAsTouched();
      this.erro.set(
        new ErroApi(
          400,
          'DADOS_INVALIDOS',
          'Preencha um nome, um email válido e os campos obrigatórios (máximo de 100 caracteres).',
        ),
      );
      return;
    }
    const dados = { nome: this.nome.trim(), email: this.email.trim() };
    const conta = this.selecionado();
    const criar = this.modo() === 'criar';
    await this.executar(
      async () => {
        const atual = criar
          ? await this.service.criar({
              ...dados,
              perfil: this.perfil,
              palavraPasse: this.palavraPasse,
            })
          : await this.service.editar(conta!.id, dados);
        this.palavraPasse = '';
        this.preencher(atual);
        this.modo.set('editar');
        return atual;
      },
      criar ? 'Utilizador criado.' : 'Dados atualizados.',
    );
    // Nunca conservar a palavra-passe, incluindo após erros da API.
    this.palavraPasse = '';
  }

  protected async guardarPerfil(): Promise<void> {
    const conta = this.selecionado();
    if (!conta || this.perfil === conta.perfil) return;
    await this.executar(
      () => this.service.alterarPerfil(conta.id, this.perfil),
      'Perfil atualizado.',
    );
  }

  protected async alterarEstado(): Promise<void> {
    const conta = this.selecionado();
    if (!conta || !this.confirmarEstado()) return;
    await this.executar(
      () => this.service.alterarEstado(conta.id, !conta.ativo),
      conta.ativo ? 'Conta desativada. Os registos foram conservados.' : 'Conta ativada.',
    );
  }

  private async executar(
    operacao: () => Promise<ContaUtilizador>,
    mensagem: string,
  ): Promise<void> {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    this.erro.set(null);
    this.sucesso.set('');
    try {
      const conta = await operacao();
      this.selecionado.set(conta);
      this.confirmarEstado.set(false);
      this.sucesso.set(mensagem);
      // A API invalida o acesso quando o próprio Administrador muda de perfil/estado.
      if (
        conta.id === this.auth.utilizador()?.id &&
        (!conta.ativo || conta.perfil !== 'Administrador')
      ) {
        this.auth.terminarSessaoLocal('revogada');
        await this.router.navigateByUrl('/login');
        return;
      }
      try {
        await this.carregarLista(this.resultado()?.numeroPagina ?? 1);
      } catch (erro) {
        this.resultado.set(null);
        this.erro.set(paraErroApi(erro));
      }
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.ocupado.set(false);
    }
  }

  private preencher(conta: ContaUtilizador): void {
    this.selecionado.set(conta);
    this.nome = conta.nome;
    this.email = conta.email;
    this.perfil = conta.perfil;
  }

  private limparFormulario(): void {
    this.selecionado.set(null);
    this.nome = '';
    this.email = '';
    this.palavraPasse = '';
    this.perfil = 'Operador';
    this.confirmarEstado.set(false);
  }
}
