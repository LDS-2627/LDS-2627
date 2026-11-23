import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Pagina } from '../../models/tipos-api';

// Navegação entre páginas de uma consulta. O prefixo identifica o ecrã nos data-testid.
@Component({
  selector: 'app-paginacao',
  styleUrl: './paginacao.scss',
  templateUrl: './paginacao.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Paginacao {
  readonly prefixo = input.required<string>();
  readonly pagina = input.required<Pagina<unknown>>();
  readonly totalPaginas = input.required<number>();
  readonly desativada = input(false);

  readonly mudarPagina = output<number>();
}
