// Testes de sistema da consulta de existências do Gestor de Stock (F005 e F011).
// Dados: e2e/seed.mts — 12 lotes de "Caixa arquivo E2E" e 1 de "Detergente E2E" na E2E-A1;
// 1 lote de "Caixa arquivo E2E" com quantidade zero na E2E-A2.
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
  await clicar(driver, 'menu-gestor-existencias');
  await elemento(driver, 'existencias-tabela');
});

afterEach(async ({ task }) => {
  if (task.result?.state === 'fail') {
    await guardarCaptura(driver, task.name);
  }
  await driver.quit();
});

describe('TC-ST-WEB-STK-001 — Campos de cada existência', () => {
  it('mostra artigo, lote, validade, localização, quantidade e unidade da existência pesquisada', async () => {
    // Arrange
    const lote = 'DET-E2E-01';

    // Act
    await pesquisar(driver, 'existencias', lote);
    await esperarTexto(driver, 'existencias-estado-pagina', '(1 registos)');

    // Assert
    const [linha] = await linhas(driver, 'existencias-tabela');
    expect(linha).toContain('Detergente E2E');
    expect(linha).toContain('DET-E2E-01');
    expect(linha).toMatch(/\d{4}-\d{2}-\d{2}/);
    expect(linha).toContain('E2E-A1');
    expect(linha).toMatch(/2\.5\d* Litro/);
  });
});

describe('TC-ST-WEB-STK-002 — Pesquisa sem distinção de maiúsculas', () => {
  it.each(['caixa arquivo e2e', 'CAIXA ARQUIVO E2E', 'CaIxA ArQuIvO e2E'])(
    'a pesquisa por "%s" devolve as mesmas 13 existências',
    async (termo) => {
      // Arrange — o ecrã abre com todas as existências

      // Act
      await pesquisar(driver, 'existencias', termo);

      // Assert
      await esperarTexto(driver, 'existencias-estado-pagina', '(13 registos)');
    },
  );
});

describe('TC-ST-WEB-STK-003 — Paginação das existências', () => {
  it('a página seguinte mostra os registos restantes e desativa o botão no fim', async () => {
    // Arrange
    await pesquisar(driver, 'existencias', 'caixa arquivo e2e');
    await esperarTexto(driver, 'existencias-estado-pagina', 'Página 1 de 2');

    // Act
    await clicar(driver, 'existencias-pagina-seguinte');
    await esperarTexto(driver, 'existencias-estado-pagina', 'Página 2 de 2');

    // Assert
    expect(await linhas(driver, 'existencias-tabela')).toHaveLength(3);
    expect(await (await elemento(driver, 'existencias-pagina-seguinte')).isEnabled()).toBe(false);
  });
});

describe('TC-ST-WEB-STK-004 — Existência com quantidade zero', () => {
  it('a localização com registos a zero é distinguida de uma localização sem registos', async () => {
    // Arrange
    await pesquisar(driver, 'existencias', 'CX-E2E-ZERO');
    await esperarTexto(driver, 'existencias-estado-pagina', '(1 registos)');

    // Act
    await clicar(driver, 'existencias-abrir-localizacao');

    // Assert
    expect(await texto(driver, 'existencias-so-quantidade-zero')).toContain('quantidade zero');
    expect(await existe(driver, 'existencias-sem-registos')).toBe(false);
    expect((await linhas(driver, 'existencias-tabela-localizacao'))[0]).toContain('CX-E2E-ZERO');
  });
});

describe('TC-ST-WEB-STK-005 — Pesquisa de existências sem resultados', () => {
  it('uma pesquisa sem correspondência mostra a indicação de ausência de resultados', async () => {
    // Arrange
    const termo = 'nao-existe-e2e';

    // Act
    await pesquisar(driver, 'existencias', termo);

    // Assert
    expect(await texto(driver, 'existencias-sem-resultados')).toContain('Não foram encontradas');
    expect(await existe(driver, 'existencias-tabela')).toBe(false);
  });
});
