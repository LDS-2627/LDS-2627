import { Pipe, PipeTransform } from '@angular/core';

// Apresenta um valor em euros vindo da API (texto com ponto decimal) no formato português,
// com 2 casas decimais. Só acrescenta zeros e troca o separador: nunca converte para number.
export function formatarValor(valor: string): string {
  const [inteira, decimal = ''] = valor.split('.');
  return `€ ${inteira},${decimal.padEnd(2, '0')}`;
}

@Pipe({ name: 'valorFormatado' })
export class ValorFormatado implements PipeTransform {
  transform(valor: string): string {
    return formatarValor(valor);
  }
}
