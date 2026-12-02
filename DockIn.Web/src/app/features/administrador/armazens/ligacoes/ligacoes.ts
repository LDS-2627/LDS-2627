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
import { FormsModule } from '@angular/forms';
import { Armazem } from '../../../../models/armazem';
import { ErroApi, paraErroApi } from '../../../../models/erro-api';
import { Ligacao, parCanonico } from '../../../../models/ligacao';
import { Localizacao } from '../../../../models/localizacao';
import { Id } from '../../../../models/tipos-api';
import { LigacaoService } from '../../../../services/ligacao';
import { LocalizacaoService } from '../../../../services/localizacao';
import { MensagemErro } from '../../../../shared/mensagem-erro/mensagem-erro';

// Máximo que a API aceita por página (tamanhoPagina ≤ 100).
const MAXIMO = 100;

// Ecrã W-ADM-05 — Ligações entre localizações do mesmo armazém (F003).
// As duas listas vêm numa só página de 100: chega para escolher a origem e o destino
// e para saber se a ligação já existe. Se houver mais, aparece um aviso.
@Component({
  imports: [FormsModule, MensagemErro],
  selector: 'app-ligacoes',
  templateUrl: './ligacoes.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Ligacoes implements OnInit {
  private readonly ligacoesService = inject(LigacaoService);
  private readonly localizacoesService = inject(LocalizacaoService);

  readonly armazem = input.required<Armazem>();
  readonly fechado = output<void>();

  protected readonly localizacoes = signal<Localizacao[]>([]);
  protected readonly ligacoes = signal<Ligacao[]>([]);
  protected readonly incompleto = signal(false);
  protected readonly aCarregar = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);

  protected origem = '';
  protected destino = '';
  protected readonly aSubmeter = signal(false);
  // Recusa feita pela Web (origem igual ao destino, ligação repetida), sem chamar a API.
  protected readonly aviso = signal<string | null>(null);
  protected readonly erroLigacao = signal<ErroApi | null>(null);
  protected readonly sucesso = signal<string | null>(null);

  // Ligação à espera de confirmação para remover.
  protected readonly confirmacao = signal<Ligacao | null>(null);
  protected readonly aRemover = signal(false);
  protected readonly erroRemocao = signal<ErroApi | null>(null);

  // Armazém inativo não deixa criar nem remover ligações (I062). A API também recusa.
  protected readonly bloqueado = computed(
    () => !this.armazem().ativo || this.aSubmeter() || this.confirmacao() !== null,
  );

  ngOnInit(): void {
    void this.carregar();
  }

  // Mostra o código da localização; se não estiver entre as carregadas, mostra o ID.
  protected codigo(id: Id): string {
    return this.localizacoes().find((l) => l.localizacaoId === id)?.codigo ?? id;
  }

  protected async guardar(): Promise<void> {
    if (this.aSubmeter()) {
      return;
    }

    this.aviso.set(null);
    this.erroLigacao.set(null);
    this.sucesso.set(null);

    if (this.origem === this.destino) {
      this.aviso.set('A origem e o destino têm de ser localizações diferentes.');
      return;
    }

    // A API não recusa uma ligação que já existe (devolve-a como se a criasse);
    // o critério da I062 pede que seja recusada, por isso a Web verifica antes.
    const [a, b] = parCanonico(this.origem, this.destino);
    if (this.ligacoes().some((l) => l.localizacaoAId === a && l.localizacaoBId === b)) {
      this.aviso.set('Esta ligação já existe.');
      return;
    }

    this.aSubmeter.set(true);

    try {
      const ligacao = await this.ligacoesService.criarLigacao(this.origem, this.destino);
      this.sucesso.set(
        `Ligação ${this.codigo(ligacao.localizacaoAId)} – ${this.codigo(ligacao.localizacaoBId)} criada.`,
      );
      this.origem = '';
      this.destino = '';
    } catch (erro) {
      this.erroLigacao.set(paraErroApi(erro));
      return;
    } finally {
      this.aSubmeter.set(false);
    }

    await this.carregar();
  }

  protected pedirRemocao(ligacao: Ligacao): void {
    this.sucesso.set(null);
    this.erroRemocao.set(null);
    this.confirmacao.set(ligacao);
  }

  protected cancelarRemocao(): void {
    this.confirmacao.set(null);
  }

  // Remover uma ligação é um DELETE real; não mexe nas localizações nem no stock.
  protected async confirmarRemocao(): Promise<void> {
    const ligacao = this.confirmacao();
    if (ligacao === null || this.aRemover()) {
      return;
    }

    this.erroRemocao.set(null);
    this.aRemover.set(true);

    try {
      await this.ligacoesService.removerLigacao(ligacao.localizacaoAId, ligacao.localizacaoBId);
      this.confirmacao.set(null);
      this.sucesso.set(
        `Ligação ${this.codigo(ligacao.localizacaoAId)} – ${this.codigo(ligacao.localizacaoBId)} removida.`,
      );
    } catch (erro) {
      // A confirmação fica aberta: o utilizador decide se tenta outra vez ou cancela.
      this.erroRemocao.set(paraErroApi(erro));
      return;
    } finally {
      this.aRemover.set(false);
    }

    await this.carregar();
  }

  private async carregar(): Promise<void> {
    this.erro.set(null);
    this.aCarregar.set(true);

    const filtro = { numeroPagina: 1, tamanhoPagina: MAXIMO, armazemId: this.armazem().id };

    try {
      const [localizacoes, ligacoes] = await Promise.all([
        this.localizacoesService.listarLocalizacoes(filtro),
        this.ligacoesService.listarLigacoes(filtro),
      ]);
      this.localizacoes.set(localizacoes.itens);
      this.ligacoes.set(ligacoes.itens);
      this.incompleto.set(Number(localizacoes.total) > MAXIMO || Number(ligacoes.total) > MAXIMO);
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aCarregar.set(false);
    }
  }
}
