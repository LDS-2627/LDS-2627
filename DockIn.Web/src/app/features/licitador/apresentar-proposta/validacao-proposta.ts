// Regras do formulário W-LIC-03, iguais às da API (SubmeterProposta.ValidarValores):
// valor > 0, < 10^15 e com até 2 casas decimais; prazo de entrega inteiro > 0.
// A validação no ecrã só ajuda o utilizador: quem decide é sempre a API.

const VALOR = /^\d{1,15}(\.\d{1,2})?$/;
const PRAZO = /^\d{1,10}$/;
const PRAZO_MAXIMO = 2147483647; // maior inteiro de 32 bits aceite pela API
// Bem escrito, mas acima do máximo: a mensagem diz o limite em vez de culpar o formato.
const VALOR_GRANDE_DEMAIS = /^\d{16,}(\.\d{1,2})?$/;

// Aceita a vírgula decimal portuguesa e devolve o valor com ponto, sem converter para number.
export function normalizarValor(texto: string): string {
  return texto.trim().replace(',', '.');
}

export function erroValor(texto: string): string | null {
  const valor = normalizarValor(texto);
  if (valor === '') return 'Indique o valor total proposto.';
  if (VALOR_GRANDE_DEMAIS.test(valor)) {
    return 'O valor total não pode ultrapassar 999 999 999 999 999,99 €.';
  }
  if (!VALOR.test(valor)) {
    return 'Indique um valor em euros com até 2 casas decimais (por exemplo, 240,50).';
  }
  if (!/[1-9]/.test(valor)) return 'O valor total tem de ser maior do que 0.';
  return null;
}

export function erroPrazo(texto: string): string | null {
  const prazo = texto.trim();
  if (prazo === '') return 'Indique o prazo de entrega.';
  if (/^\d+$/.test(prazo) && (prazo.length > 10 || Number(prazo) > PRAZO_MAXIMO)) {
    return 'O prazo de entrega não pode ultrapassar 2 147 483 647 dias.';
  }
  if (!PRAZO.test(prazo) || Number(prazo) < 1) {
    return 'O prazo de entrega tem de ser um número inteiro de dias maior do que 0.';
  }
  return null;
}
