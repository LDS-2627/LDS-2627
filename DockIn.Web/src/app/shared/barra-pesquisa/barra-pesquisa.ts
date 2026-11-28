import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';

// Caixa de pesquisa com botão Consultar. O prefixo identifica o ecrã nos data-testid.
@Component({
  imports: [FormsModule],
  selector: 'app-barra-pesquisa',
  styleUrl: './barra-pesquisa.scss',
  templateUrl: './barra-pesquisa.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BarraPesquisa {
  readonly prefixo = input.required<string>();
  readonly rotulo = input.required<string>();
  readonly desativada = input(false);

  readonly consultar = output<string>();

  protected pesquisa = '';
}
