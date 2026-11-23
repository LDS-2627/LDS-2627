// Testes de sistema dos alertas de stock baixo do Gestor de Stock (F010).
// Dados: e2e/dados/cenario.mts, preparados através da API pelo seed.
import { describe, expect, it } from 'vitest';
import { CENARIO } from '../dados/cenario.mts';
import { prepararBrowser } from '../suporte/browser';
import { esperarTexto, existe, linhas, pesquisar, texto } from '../suporte/apoio';

const browser = prepararBrowser('alertas-stock-baixo');

describe('TC-ST-WEB-STK-010 — Artigo abaixo do mínimo', () => {
  it('mostra um único alerta com o total e o nível mínimo do artigo', async () => {
    // Arrange
    const artigo = CENARIO.artigos.detergente;

    // Act
    await pesquisar(browser.driver, 'alertas-stock-baixo', artigo.nome);
    await esperarTexto(browser.driver, 'alertas-stock-baixo-estado-pagina', '(1 registos)');

    // Assert
    const [linha] = await linhas(browser.driver, 'alertas-stock-baixo-tabela');
    expect(linha).toMatch(/Detergente E2E\s+Litro\s+2\.50*\s+5(\.0+)?$/);
  });
});

describe('TC-ST-WEB-STK-011 — Artigos sem alerta de stock baixo', () => {
  it.each([CENARIO.artigos.caixa.nome, CENARIO.artigos.semMinimo.nome])(
    'o artigo "%s", com stock suficiente ou mínimo zero, não aparece',
    async (nome) => {
      // Arrange — o ecrã abre com todos os alertas

      // Act
      await pesquisar(browser.driver, 'alertas-stock-baixo', nome);

      // Assert
      expect(await texto(browser.driver, 'alertas-stock-baixo-sem-resultados')).toContain(
        'Não foram encontrados',
      );
      expect(await existe(browser.driver, 'alertas-stock-baixo-tabela')).toBe(false);
    },
  );
});
