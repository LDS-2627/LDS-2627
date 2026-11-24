import { erroPrazo, erroValor, normalizarValor } from './validacao-proposta';

describe('TC-UT-WEB-LIC-105 — Validação do valor total da proposta', () => {
  it.each([
    ['0.01', 'o mínimo'],
    ['240.5', 'uma casa decimal'],
    ['240,50', 'a vírgula decimal'],
    ['999999999999999.99', 'o máximo'],
    ['  15  ', 'espaços à volta'],
  ])('aceita %s (%s)', (valor) => {
    // Act + Assert
    expect(erroValor(valor)).toBeNull();
  });

  it.each([
    ['', 'Indique o valor total proposto.'],
    ['0', 'O valor total tem de ser maior do que 0.'],
    ['0.00', 'O valor total tem de ser maior do que 0.'],
    ['-1', 'Indique um valor em euros com até 2 casas decimais (por exemplo, 240,50).'],
    ['0.001', 'Indique um valor em euros com até 2 casas decimais (por exemplo, 240,50).'],
    ['1e3', 'Indique um valor em euros com até 2 casas decimais (por exemplo, 240,50).'],
    ['1.234,5', 'Indique um valor em euros com até 2 casas decimais (por exemplo, 240,50).'],
  ])('recusa "%s"', (valor, mensagem) => {
    // Act + Assert
    expect(erroValor(valor)).toBe(mensagem);
  });

  it.each(['1000000000000000', '2222222222222222222222', '1000000000000000,50'])(
    'recusa "%s" por ultrapassar o máximo',
    (valor) => {
      // Act + Assert
      expect(erroValor(valor)).toBe('O valor total não pode ultrapassar 999 999 999 999 999,99 €.');
    },
  );

  it('troca a vírgula por ponto sem arredondar', () => {
    // Act + Assert
    expect(normalizarValor(' 999999999999999,99 ')).toBe('999999999999999.99');
  });
});

describe('TC-UT-WEB-LIC-106 — Validação do prazo de entrega', () => {
  it.each(['1', '15', '2147483647'])('aceita %s dias', (prazo) => {
    // Act + Assert
    expect(erroPrazo(prazo)).toBeNull();
  });

  it('pede o prazo quando está vazio', () => {
    // Act + Assert
    expect(erroPrazo('  ')).toBe('Indique o prazo de entrega.');
  });

  it.each(['2147483648', '10000000000000000000'])(
    'recusa "%s" por ultrapassar o máximo',
    (prazo) => {
      // Act + Assert
      expect(erroPrazo(prazo)).toBe('O prazo de entrega não pode ultrapassar 2 147 483 647 dias.');
    },
  );

  it.each(['0', '-1', '1.5', 'abc'])('recusa "%s"', (prazo) => {
    // Act + Assert
    expect(erroPrazo(prazo)).toBe(
      'O prazo de entrega tem de ser um número inteiro de dias maior do que 0.',
    );
  });
});
