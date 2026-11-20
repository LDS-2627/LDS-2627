import { CASAS_DECIMAIS, UnidadeMedida } from '../models/catalogo';
import { Quantidade } from '../models/tipos-api';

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

function mensagemCasasDecimais(unidade: UnidadeMedida, casas: number): string {
  return casas === 0
    ? `A unidade ${unidade} não aceita casas decimais.`
    : `A unidade ${unidade} aceita no máximo ${casas} casas decimais.`;
}
