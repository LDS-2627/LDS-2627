import { formatarValor } from './valor-formatado';

describe('TC-UT-WEB-LIC-108 — formatarValor', () => {
  it.each([
    ['240.00', '€ 240,00'],
    ['240.5', '€ 240,50'],
    ['240', '€ 240,00'],
    ['0.01', '€ 0,01'],
    ['999999999999999.99', '€ 999999999999999,99'],
  ])('apresenta %s como %s sem arredondar', (valor, esperado) => {
    // Act + Assert
    expect(formatarValor(valor)).toBe(esperado);
  });
});
