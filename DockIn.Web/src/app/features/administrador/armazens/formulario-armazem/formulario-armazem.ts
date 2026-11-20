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
import { Armazem, DadosArmazem } from '../../../../models/armazem';
import { ErroApi, paraErroApi } from '../../../../models/erro-api';
import { ArmazemService } from '../../../../services/armazem';
import { MensagemErro } from '../../../../shared/mensagem-erro/mensagem-erro';

// Criação e edição de um armazém (F002), aberto a partir do ecrã W-ADM-03.
// O protótipo não tem ecrã próprio para o armazém: segue a disposição de W-ADM-04
// (campos lado a lado e botão "Guardar …").
@Component({
  imports: [FormsModule, MensagemErro],
  selector: 'app-formulario-armazem',
  templateUrl: './formulario-armazem.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioArmazem implements OnInit {
  private readonly service = inject(ArmazemService);

  // Sem armazém, o formulário cria um novo; com armazém, edita esse.
  readonly armazem = input<Armazem | null>(null);

  // Só é emitido depois de a API confirmar a gravação.
  readonly guardado = output<Armazem>();
  readonly cancelado = output<void>();

  protected nome = '';
  protected descricao = '';

  protected readonly aSubmeter = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);

  protected readonly titulo = computed(() => (this.armazem() ? 'Editar armazém' : 'Criar armazém'));

  ngOnInit(): void {
    const armazem = this.armazem();
    this.nome = armazem?.nome ?? '';
    this.descricao = armazem?.descricao ?? '';
  }

  protected async guardar(): Promise<void> {
    if (this.aSubmeter()) {
      return;
    }

    // A API recusa uma descrição só com espaços: descrição vazia vai como null.
    const dados: DadosArmazem = {
      nome: this.nome.trim(),
      descricao: this.descricao.trim() || null,
    };

    this.erro.set(null);
    this.aSubmeter.set(true);

    try {
      const armazem = this.armazem();
      const resultado = armazem
        ? await this.service.atualizarArmazem(armazem.id, dados)
        : await this.service.criarArmazem(dados);
      this.guardado.emit(resultado);
    } catch (erro) {
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aSubmeter.set(false);
    }
  }
}
