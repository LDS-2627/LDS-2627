// Testes de sistema dos alertas de validade do Gestor de Stock (F009).
// Dados: e2e/dados/cenario.mts, preparados através da API pelo seed.
import { describe, expect, it } from 'vitest';
import {
  CENARIO,
  PREFIXO_LOTE_VALIDADE,
  PREFIXO_LOTE_VALIDADE_ZERO,
  VALIDADES,
} from '../dados/cenario.mts';
import { prepararBrowser } from '../suporte/browser';
import { esperarTexto, existe, linhas, pesquisar, texto } from '../suporte/apoio';

const browser = prepararBrowser('alertas-validade');

describe('TC-ST-WEB-STK-008 — Lotes dentro da janela de 30 dias', () => {
  it.each([VALIDADES.hoje, VALIDADES.ultimoDiaDaJanela])(
    'o lote com validade %s aparece nos próximos e não nos expirados',
    async (validade) => {
      // Arrange
      const lote = `${PREFIXO_LOTE_VALIDADE}${validade}`;

      // Act
      await pesquisar(browser.driver, 'alertas-validade', lote);
      await esperarTexto(browser.driver, 'alertas-validade-estado-pagina', '(1 registos)');

      // Assert
      const [linha] = await linhas(browser.driver, 'alertas-validade-proximos');
      expect(linha).toContain(CENARIO.artigos.iogurte.nome);
      expect(linha).toContain(lote);
      expect(linha).toContain(CENARIO.localizacoes.comValidades);
      expect(linha).toContain('5 Unidade');
      expect(await existe(browser.driver, 'alertas-validade-expirados')).toBe(false);
    },
  );
});

describe('TC-ST-WEB-STK-009 — Lote fora da janela de 30 dias', () => {
  it('o lote que expira daqui a 31 dias não gera alerta', async () => {
    // Arrange
    const lote = `${PREFIXO_LOTE_VALIDADE}${VALIDADES.foraDaJanela}`;

    // Act
    await pesquisar(browser.driver, 'alertas-validade', lote);

    // Assert
    expect(await texto(browser.driver, 'alertas-validade-sem-resultados')).toContain(
      'Não foram encontrados',
    );
  });
});

describe('TC-ST-WEB-STK-012 — Lote com quantidade zero dentro da janela', () => {
  it('o lote que expira hoje sem quantidade disponível não gera alerta', async () => {
    // Arrange
    const lote = `${PREFIXO_LOTE_VALIDADE_ZERO}${VALIDADES.hoje}`;

    // Act
    await pesquisar(browser.driver, 'alertas-validade', lote);

    // Assert
    expect(await texto(browser.driver, 'alertas-validade-sem-resultados')).toContain(
      'Não foram encontrados',
    );
  });
});
