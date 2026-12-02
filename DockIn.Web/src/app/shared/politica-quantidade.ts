import { CASAS_DECIMAIS, eUnidadeMedida, UnidadeMedida } from '../models/catalogo';
import { Quantidade } from '../models/tipos-api';
import { formatarQuantidade } from './quantidade-formatada';

// Limite superior exclusivo das quantidades (modelo de dados m3 v02: numeric(18,3), < 10^15).
const DIGITOS_INTEIROS_MAXIMOS = 15;

export type ResultadoQuantidade =
  { valida: true; quantidade: Quantidade } | { valida: false; mensagem: string };

// Valida uma quantidade escrita pelo utilizador para a unidade indicada (≥ 0 e < 10^15).
// Trabalha sobre o texto, sem converter para number: valores com casas a mais são
// rejeitados, nunca arredondados. Aceita vírgula ou ponto e devolve sempre com ponto.
export function validarQuantidade(texto: string, unidade: UnidadeMedida): ResultadoQuantidade {
  const valor = texto.trim().replace(',', '.');
  const partes = /^(\d+)(?:\.(\d+))?$/.exec(valor);

  if (!partes) {
    return { valida: false, mensagem: 'Indique um número igual ou superior a 0.' };
  }

  const [, inteiros, decimais = ''] = partes;
  const casas = CASAS_DECIMAIS[unidade];

  if (decimais.length > casas) {
    return { valida: false, mensagem: mensagemCasasDecimais(unidade, casas) };
  }

  if (inteiros.replace(/^0+(?=\d)/, '').length > DIGITOS_INTEIROS_MAXIMOS) {
    return { valida: false, mensagem: 'A quantidade tem de ser inferior a 10^15.' };
  }

  return { valida: true, quantidade: valor };
}

// Compara duas quantidades já normalizadas (com ponto) sem converter para number.
// Devolve um valor negativo se a < b, 0 se forem iguais e positivo se a > b.
export function compararQuantidades(a: Quantidade, b: Quantidade): number {
  const [inteirosA, decimaisA] = partesQuantidade(a);
  const [inteirosB, decimaisB] = partesQuantidade(b);

  if (inteirosA.length !== inteirosB.length) {
    return inteirosA.length - inteirosB.length;
  }

  const casas = Math.max(decimaisA.length, decimaisB.length);
  const digitosA = inteirosA + decimaisA.padEnd(casas, '0');
  const digitosB = inteirosB + decimaisB.padEnd(casas, '0');

  // Com o mesmo número de dígitos, a ordem do texto é a ordem numérica.
  if (digitosA === digitosB) {
    return 0;
  }
  return digitosA < digitosB ? -1 : 1;
}

// F006: além das regras gerais, a quantidade a alocar tem de ser > 0 e não pode exceder
// a quantidade disponível na origem. A validação definitiva continua a ser a da API.
export function validarQuantidadeAlocacao(
  texto: string,
  unidade: string,
  disponivel: Quantidade,
): ResultadoQuantidade {
  if (!eUnidadeMedida(unidade)) {
    return { valida: false, mensagem: `Unidade de medida desconhecida: ${unidade}.` };
  }

  const resultado = validarQuantidade(texto, unidade);
  if (!resultado.valida) {
    return resultado;
  }

  if (compararQuantidades(resultado.quantidade, '0') <= 0) {
    return { valida: false, mensagem: 'A quantidade a alocar tem de ser superior a 0.' };
  }
  if (compararQuantidades(resultado.quantidade, disponivel) > 0) {
    return {
      valida: false,
      mensagem: `A quantidade não pode exceder a disponível na origem (${formatarQuantidade(disponivel, unidade)} ${unidade}).`,
    };
  }

  return resultado;
}

// Separa a parte inteira (sem zeros à esquerda) da parte decimal.
function partesQuantidade(quantidade: Quantidade): [string, string] {
  const [inteiros, decimais = ''] = quantidade.split('.');
  return [inteiros.replace(/^0+(?=\d)/, ''), decimais];
}

function mensagemCasasDecimais(unidade: UnidadeMedida, casas: number): string {
  return casas === 0
    ? `A unidade ${unidade} não aceita casas decimais.`
    : `A unidade ${unidade} aceita no máximo ${casas} casas decimais.`;
}
