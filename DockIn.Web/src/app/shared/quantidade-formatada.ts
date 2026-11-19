import { Pipe, PipeTransform } from '@angular/core';
import { Quantidade } from '../models/tipos-api';

// Remove apenas casas decimais nulas nas unidades inteiras, sem arredondar nem converter para number.
export function formatarQuantidade(quantidade: Quantidade, unidade: string): string {
  if (unidade === 'Unidade' || unidade === 'Caixa') {
    return quantidade.replace(/\.0+$/, '');
  }

  return quantidade;
}

@Pipe({ name: 'quantidadeFormatada' })
export class QuantidadeFormatada implements PipeTransform {
  transform(quantidade: Quantidade, unidade: string): string {
    return formatarQuantidade(quantidade, unidade);
  }
}
