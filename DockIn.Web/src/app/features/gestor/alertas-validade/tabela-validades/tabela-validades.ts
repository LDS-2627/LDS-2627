import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AlertaValidade } from '../../../../models/alertas';
import { QuantidadeFormatada } from '../../../../shared/quantidade-formatada';

// Tabela de uma das secções dos alertas de validade. O testId identifica a secção.
@Component({
  imports: [QuantidadeFormatada],
  selector: 'app-tabela-validades',
  styleUrl: './tabela-validades.scss',
  templateUrl: './tabela-validades.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TabelaValidades {
  readonly alertas = input.required<AlertaValidade[]>();
  readonly testId = input.required<string>();
}
