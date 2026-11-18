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
import { Armazem } from '../../../../../models/armazem';
import { ErroApi, paraErroApi } from '../../../../../models/erro-api';
import { DadosLocalizacao, Localizacao } from '../../../../../models/localizacao';
import { LocalizacaoService } from '../../../../../services/localizacao';
import { MensagemErro } from '../../../../../shared/mensagem-erro/mensagem-erro';

// Tipos do protótipo W-ADM-04. A API aceita qualquer texto; a lista fecha-se aqui.
export const TIPOS_LOCALIZACAO = ['Entrada', 'Armazenamento', 'Preparação', 'Saída'];

// Ecrã W-ADM-04 — Criar/editar localização (F003): Identificação, Tipo, Armazém.
// O armazém é o da lista aberta e não muda na edição (PUT /localizacoes/{id} não o recebe).
@Component({
  imports: [FormsModule, MensagemErro],
  selector: 'app-formulario-localizacao',
  templateUrl: './formulario-localizacao.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioLocalizacao implements OnInit {
  private readonly service = inject(LocalizacaoService);

  readonly armazem = input.required<Armazem>();
  // Sem localização, o formulário cria uma nova; com localização, edita essa.
  readonly localizacao = input<Localizacao | null>(null);

  // Só é emitido depois de a API confirmar a gravação.
  readonly guardado = output<Localizacao>();
  readonly cancelado = output<void>();

  // Ao editar uma localização com outro tipo (ex.: "Prateleira"), esse tipo também aparece,
  // para a caixa não ficar vazia e o tipo atual poder ser mantido.
  protected readonly tipos = computed(() => {
    const atual = this.localizacao()?.tipo;
    return atual && !TIPOS_LOCALIZACAO.includes(atual)
      ? [...TIPOS_LOCALIZACAO, atual]
      : TIPOS_LOCALIZACAO;
  });
  protected codigo = '';
  protected tipo = '';

  protected readonly aSubmeter = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);

  protected readonly titulo = computed(() =>
    this.localizacao() ? 'Editar localização' : 'Criar localização',
  );

  ngOnInit(): void {
    const localizacao = this.localizacao();
    this.codigo = localizacao?.codigo ?? '';
    this.tipo = localizacao?.tipo ?? '';
  }

  protected async guardar(): Promise<void> {
    if (this.aSubmeter()) {
      return;
    }

    const dados: DadosLocalizacao = { codigo: this.codigo.trim(), tipo: this.tipo };

    this.erro.set(null);
    this.aSubmeter.set(true);

    try {
      // Código repetido no armazém (409) ou armazém inativo: a mensagem da API aparece no formulário.
      const localizacao = this.localizacao();
      const resultado = localizacao
        ? await this.service.atualizarLocalizacao(localizacao.localizacaoId, dados)
        : await this.service.criarLocalizacao({ ...dados, armazemId: this.armazem().id });
      this.guardado.emit(resultado);
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aSubmeter.set(false);
    }
  }
}
