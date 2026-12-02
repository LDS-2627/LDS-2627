import { MinhaProposta, prazoTerminado, resultadoProposta } from './participacao-licitacoes';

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

describe('TC-UT-WEB-LIC-110 — resultadoProposta', () => {
  const proposta: MinhaProposta = {
    id: '310',
    licitacaoId: '12',
    licitadorId: '7',
    valorTotal: '240.00',
    prazoEntregaDias: 15,
    dataSubmissao: '2026-11-20T10:00:00Z',
    selecionada: false,
  };

  it.each([
    [false, false, 'Pendente'],
    [false, true, 'Pendente'],
    [true, true, 'Selecionada'],
    [true, false, 'Não selecionada'],
  ] as const)(
    'com a licitação encerrada=%s e a proposta selecionada=%s dá %s',
    (encerrada, selecionada, esperado) => {
      // Act
      const resultado = resultadoProposta({ ...proposta, selecionada }, encerrada);

      // Assert
      expect(resultado).toBe(esperado);
    },
  );
});
