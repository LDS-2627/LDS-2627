import { Pipe, PipeTransform } from '@angular/core';
import { Quantidade } from '../models/tipos-api';

@Pipe({ name: 'quantidadeFormatada' })
export class QuantidadeFormatada implements PipeTransform {
  transform(quantidade: Quantidade, unidade: string): string {
    if (unidade === 'Unidade' || unidade === 'Caixa') {
      // Remove apenas casas decimais nulas, sem arredondar nem converter para number.
      return quantidade.replace(/\.0+$/, '');
    }

    return quantidade;
  }
}
