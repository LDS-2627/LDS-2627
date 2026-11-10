import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FormsModule } from '@angular/forms';

@Component({
  imports: [FormsModule],
  selector: 'app-existencias',
  styleUrl: './existencias.scss',
  templateUrl: './existencias.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Existencias {
  protected pesquisa = '';

  protected consultar(): void {

  }
}
