import { prazoTerminado } from './participacao-licitacoes';

describe('TC-UT-WEB-LIC-103 — prazoTerminado', () => {
  const prazo = '2026-12-10T18:00:00Z';

  it.each([
    ['um segundo antes do prazo', '2026-12-10T17:59:59Z', false],
    ['no próprio instante do prazo', '2026-12-10T18:00:00Z', true],
    ['um segundo depois do prazo', '2026-12-10T18:00:01Z', true],
  ])('indica o prazo %s', (_caso, agora, esperado) => {
    // Act
    const resultado = prazoTerminado(prazo, new Date(agora));

    // Assert
    expect(resultado).toBe(esperado);
  });
});
