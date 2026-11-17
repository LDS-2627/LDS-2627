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

const TAMANHO_PAGINA = 10;

// Localizações de um armazém (F003), abertas a partir do ecrã W-ADM-03.
// Colunas do protótipo: Localização, Tipo, Estado. Inativas continuam na lista, identificadas.
@Component({
  imports: [MensagemErro],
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
