import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ErroApi } from '../../models/erro-api';

// Mostra um ErroApi de forma igual em todos os ecrãs.
@Component({
  selector: 'app-mensagem-erro',
  styleUrl: './mensagem-erro.scss',
  templateUrl: './mensagem-erro.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MensagemErro {
  readonly erro = input<ErroApi | null>(null);

  protected readonly detalhes = computed(() => Object.values(this.erro()?.erros ?? {}).flat());
}
