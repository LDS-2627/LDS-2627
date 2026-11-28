import { UnidadeMedida } from '../models/catalogo';
import { Quantidade } from '../models/tipos-api';
import {
  compararQuantidades,
  validarQuantidade,
  validarQuantidadeAlocacao,
} from './politica-quantidade';

describe('TC-UT-WEB-ART-004 — validarQuantidade', () => {
  it.each<[string, UnidadeMedida, string]>([
    ['0', 'Unidade', '0'],
    ['1', 'Unidade', '1'],
    ['20', 'Caixa', '20'],
    ['999999999999999', 'Unidade', '999999999999999'],
    ['0', 'Litro', '0'],
    ['0.001', 'Litro', '0.001'],
    ['5.5', 'Quilograma', '5.5'],
    ['999999999999999.999', 'Quilograma', '999999999999999.999'],
    ['  7  ', 'Caixa', '7'],
    ['2,250', 'Litro', '2.250'],
  ])('aceita "%s" em %s e devolve "%s"', (texto, unidade, esperado) => {
    // Arrange — texto, unidade e resultado esperado vindos do it.each

    // Act
    const resultado = validarQuantidade(texto, unidade);

    // Assert
    expect(resultado).toEqual({ valida: true, quantidade: esperado });
  });

  it.each<[string, UnidadeMedida]>([
    ['0.5', 'Unidade'],
    ['1.0', 'Caixa'],
    ['0.0001', 'Litro'],
    ['1.2345', 'Quilograma'],
  ])('rejeita "%s" em %s por ter casas a mais, sem arredondar', (texto, unidade) => {
    // Arrange — texto e unidade vindos do it.each

    // Act
    const resultado = validarQuantidade(texto, unidade);

    // Assert
    expect(resultado.valida).toBe(false);
  });

  it.each<[string, UnidadeMedida]>([
    ['1000000000000000', 'Unidade'],
    ['1000000000000000.000', 'Litro'],
  ])('rejeita "%s" em %s por não ser inferior a 10^15', (texto, unidade) => {
    // Arrange — texto e unidade vindos do it.each

    // Act
    const resultado = validarQuantidade(texto, unidade);

    // Assert
    expect(resultado).toEqual({
      valida: false,
      mensagem: 'A quantidade tem de ser inferior a 10^15.',
    });
  });

  it.each(['-1', '-0.001', 'abc', '1e3', '1.', '.5', '', '   '])(
    'rejeita "%s" por não ser um número igual ou superior a 0',
    (texto) => {
      // Arrange — texto vindo do it.each, na unidade Litro

      // Act
      const resultado = validarQuantidade(texto, 'Litro');

      // Assert
      expect(resultado).toEqual({
        valida: false,
        mensagem: 'Indique um número igual ou superior a 0.',
      });
    },
  );

  it.each<[UnidadeMedida, string]>([
    ['Unidade', 'A unidade Unidade não aceita casas decimais.'],
    ['Litro', 'A unidade Litro aceita no máximo 3 casas decimais.'],
    ['Caixa', 'A unidade Caixa não aceita casas decimais.'],
  ])('explica o limite de casas decimais de %s', (unidade, mensagem) => {
    // Arrange — unidade e mensagem vindas do it.each, com o texto 1.0001

    // Act
    const resultado = validarQuantidade('1.0001', unidade);

    // Assert
    expect(resultado).toEqual({ valida: false, mensagem });
  });
});

describe('TC-UT-WEB-STK-001 — validarQuantidadeAlocacao', () => {
  // Fronteiras da F006: o menor valor positivo da unidade e o valor igual ao disponível na origem.
  it.each<[string, string, Quantidade]>([
    ['1', 'Unidade', '30'],
    ['30', 'Unidade', '30'],
    ['0.001', 'Litro', '2.500'],
    ['2.500', 'Litro', '2.500'],
  ])('aceita "%s" em %s com %s disponível', (texto, unidade, disponivel) => {
    // Arrange — texto, unidade e quantidade disponível vindos do it.each

    // Act
    const resultado = validarQuantidadeAlocacao(texto, unidade, disponivel);

    // Assert
    expect(resultado).toEqual({ valida: true, quantidade: texto });
  });

  it.each<[string, string, Quantidade, string]>([
    ['0', 'Unidade', '30', 'A quantidade a alocar tem de ser superior a 0.'],
    ['31', 'Unidade', '30', 'A quantidade não pode exceder a disponível na origem (30 Unidade).'],
    ['1.5', 'Unidade', '30', 'A unidade Unidade não aceita casas decimais.'],
    ['0.000', 'Litro', '2.500', 'A quantidade a alocar tem de ser superior a 0.'],
    [
      '2.501',
      'Litro',
      '2.500',
      'A quantidade não pode exceder a disponível na origem (2.500 Litro).',
    ],
    ['1', 'Metro', '30', 'Unidade de medida desconhecida: Metro.'],
  ])('rejeita "%s" em %s com %s disponível', (texto, unidade, disponivel, mensagem) => {
    // Arrange — texto, unidade, quantidade disponível e mensagem vindos do it.each

    // Act
    const resultado = validarQuantidadeAlocacao(texto, unidade, disponivel);

    // Assert
    expect(resultado).toEqual({ valida: false, mensagem });
  });
});

describe('TC-UT-WEB-STK-002 — compararQuantidades', () => {
  // Só interessa o sinal do resultado: negativo (a < b), zero (a = b) ou positivo (a > b).
  it.each<[Quantidade, Quantidade, number, string]>([
    ['30', '30', 0, 'iguais, sem casas decimais'],
    ['2.500', '2.5', 0, 'iguais, com número diferente de casas decimais'],
    ['0', '0.000', 0, 'zero escrito de duas formas'],
    ['007', '7', 0, 'zeros à esquerda ignorados'],
    ['29', '30', -1, 'menor por 1'],
    ['31', '30', 1, 'maior por 1'],
    ['2.499', '2.500', -1, 'menor por 0,001'],
    ['2.501', '2.500', 1, 'maior por 0,001'],
    ['9', '10', -1, 'menor com menos dígitos inteiros (o texto "9" vem depois de "10")'],
    ['10', '9', 1, 'maior com mais dígitos inteiros'],
    ['0.999', '1', -1, 'menor só com parte decimal'],
    [
      '999999999999999.999',
      '999999999999999.998',
      1,
      'maior no limite, onde um number perde precisão',
    ],
  ])('compara "%s" com "%s" e devolve o sinal %i (%s)', (a, b, sinal) => {
    // Act
    const resultado = compararQuantidades(a, b);

    // Assert
    expect(Math.sign(resultado)).toBe(sinal);
  });
});
