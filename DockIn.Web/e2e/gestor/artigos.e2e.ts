// Testes de sistema da pesquisa de artigos do Gestor de Stock (F011).
// Dados: e2e/dados/cenario.mts, preparados através da API pelo seed.
import { describe, expect, it } from 'vitest';
import { CENARIO } from '../dados/cenario.mts';
import { prepararBrowser } from '../suporte/browser';
import { esperarTexto, existe, linhas, pesquisar, texto } from '../suporte/apoio';

const browser = prepararBrowser('artigos');

describe('TC-ST-WEB-STK-006 — Pesquisa de artigos pelo nome', () => {
  it.each([
    CENARIO.artigos.detergente.nome.toLowerCase(),
    CENARIO.artigos.detergente.nome.toUpperCase(),
    CENARIO.artigos.detergente.nome,
  ])('a pesquisa por "%s" encontra o artigo e mostra os seus dados', async (termo) => {
    // Arrange — o ecrã abre com todos os artigos

    // Act
    await pesquisar(browser.driver, 'artigos', termo);
    await esperarTexto(browser.driver, 'artigos-estado-pagina', '(1 registos)');

    // Assert
    const [linha] = await linhas(browser.driver, 'artigos-tabela');
    expect(linha).toContain(CENARIO.artigos.detergente.nome);
    expect(linha).toContain(CENARIO.artigos.detergente.unidade);
    expect(linha).toContain('Exige');
    expect(linha).toContain('ativo');
  });
});

describe('TC-ST-WEB-STK-007 — Pesquisa de artigos sem resultados', () => {
  it('uma pesquisa sem correspondência mostra a indicação de ausência de resultados', async () => {
    // Arrange
    const termo = CENARIO.pesquisaSemResultados;

    // Act
    await pesquisar(browser.driver, 'artigos', termo);

    // Assert
    expect(await texto(browser.driver, 'artigos-sem-resultados')).toContain(
      'Não foram encontrados',
    );
    expect(await existe(browser.driver, 'artigos-tabela')).toBe(false);
  });
});
