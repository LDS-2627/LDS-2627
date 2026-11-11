// Testes de sistema da pesquisa de artigos do Gestor de Stock (F011).
// Dados: e2e/seed.mts — artigos "Caixa arquivo E2E" e "Detergente E2E".
import { WebDriver } from 'selenium-webdriver';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import {
  abrirBrowser,
  clicar,
  elemento,
  entrar,
  esperarTexto,
  existe,
  guardarCaptura,
  linhas,
  pesquisar,
  texto,
} from '../apoio';

let driver: WebDriver;

beforeEach(async () => {
  driver = await abrirBrowser();
  await entrar(driver, 'gestor');
  await clicar(driver, 'menu-gestor-artigos');
  await elemento(driver, 'artigos-tabela');
});

afterEach(async ({ task }) => {
  if (task.result?.state === 'fail') {
    await guardarCaptura(driver, task.name);
  }
  await driver.quit();
});

describe('TC-ST-WEB-STK-006 — Pesquisa de artigos pelo nome', () => {
  it.each(['detergente e2e', 'DETERGENTE E2E', 'DeTeRgEnTe E2e'])(
    'a pesquisa por "%s" encontra o artigo e mostra os seus dados',
    async (termo) => {
      // Arrange — o ecrã abre com todos os artigos

      // Act
      await pesquisar(driver, 'artigos', termo);
      await esperarTexto(driver, 'artigos-estado-pagina', '(1 registos)');

      // Assert
      const [linha] = await linhas(driver, 'artigos-tabela');
      expect(linha).toContain('Detergente E2E');
      expect(linha).toContain('Litro');
      expect(linha).toContain('Exige');
      expect(linha).toContain('ativo');
    },
  );
});

describe('TC-ST-WEB-STK-007 — Pesquisa de artigos sem resultados', () => {
  it('uma pesquisa sem correspondência mostra a indicação de ausência de resultados', async () => {
    // Arrange
    const termo = 'nao-existe-e2e';

    // Act
    await pesquisar(driver, 'artigos', termo);

    // Assert
    expect(await texto(driver, 'artigos-sem-resultados')).toContain('Não foram encontrados');
    expect(await existe(driver, 'artigos-tabela')).toBe(false);
  });
});
