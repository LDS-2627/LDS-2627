import { UnidadeMedida } from '../models/catalogo';
import { validarQuantidade } from './politica-quantidade';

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
  ])('explica o limite de casas decimais de %s', (unidade, mensagem) => {
    // Arrange — unidade e mensagem vindas do it.each, com o texto 1.0001

    // Act
    const resultado = validarQuantidade('1.0001', unidade);

    // Assert
    expect(resultado).toEqual({ valida: false, mensagem });
  });
});
