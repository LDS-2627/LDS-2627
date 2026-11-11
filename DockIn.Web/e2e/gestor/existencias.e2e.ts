// Testes de sistema da consulta de existências do Gestor de Stock (F005 e F011).
// Dados: e2e/dados/cenario.mts, preparados através da API pelo seed.
import { describe, expect, it } from 'vitest';
import { CENARIO, EXISTENCIAS } from '../dados/cenario.mts';
import { prepararBrowser } from '../suporte/browser';
import { clicar, elemento, esperarTexto, existe, linhas, pesquisar, texto } from '../suporte/apoio';

const browser = prepararBrowser('existencias');
const detergente = EXISTENCIAS.find((e) => e.artigo === 'detergente')!;
const loteZero = EXISTENCIAS.find((e) => e.localizacao === 'aZero')!;
const totalCaixas = EXISTENCIAS.filter((e) => e.artigo === 'caixa').length;

describe('TC-ST-WEB-STK-001 — Campos de cada existência', () => {
  it('mostra artigo, lote, validade, localização, quantidade e unidade da existência pesquisada', async () => {
    // Arrange
    const lote = detergente.referencia;

    // Act
    await pesquisar(browser.driver, 'existencias', lote);
    await esperarTexto(browser.driver, 'existencias-estado-pagina', '(1 registos)');

    // Assert
    const [linha] = await linhas(browser.driver, 'existencias-tabela');
    expect(linha).toContain(CENARIO.artigos.detergente.nome);
    expect(linha).toContain(detergente.referencia);
    expect(linha).toMatch(/\d{4}-\d{2}-\d{2}/);
    expect(linha).toContain(CENARIO.localizacoes.comStock);
    const quantidade = linha.match(
      new RegExp(String.raw`(\d+(?:\.\d+)?)\s+${CENARIO.artigos.detergente.unidade}`),
    );
    expect(quantidade).not.toBeNull();
    expect(Number(quantidade![1])).toBe(Number(detergente.quantidade));
  });
});

describe('TC-ST-WEB-STK-002 — Pesquisa sem distinção de maiúsculas', () => {
  it.each([
    CENARIO.artigos.caixa.nome.toLowerCase(),
    CENARIO.artigos.caixa.nome.toUpperCase(),
    CENARIO.artigos.caixa.nome,
  ])('a pesquisa por "%s" devolve as mesmas 13 existências', async (termo) => {
    // Arrange — o ecrã abre com todas as existências

    // Act
    await pesquisar(browser.driver, 'existencias', termo);

    // Assert
    await esperarTexto(browser.driver, 'existencias-estado-pagina', `(${totalCaixas} registos)`);
  });
});

describe('TC-ST-WEB-STK-003 — Paginação das existências', () => {
  it('a página seguinte mostra os registos restantes e desativa o botão no fim', async () => {
    // Arrange
    await pesquisar(browser.driver, 'existencias', CENARIO.artigos.caixa.nome);
    await esperarTexto(browser.driver, 'existencias-estado-pagina', 'Página 1 de 2');

    // Act
    await clicar(browser.driver, 'existencias-pagina-seguinte');
    await esperarTexto(browser.driver, 'existencias-estado-pagina', 'Página 2 de 2');

    // Assert
    expect(await linhas(browser.driver, 'existencias-tabela')).toHaveLength(totalCaixas - 10);
    expect(await (await elemento(browser.driver, 'existencias-pagina-seguinte')).isEnabled()).toBe(
      false,
    );
  });
});

describe('TC-ST-WEB-STK-004 — Existência com quantidade zero', () => {
  it('a localização com registos a zero é distinguida de uma localização sem registos', async () => {
    // Arrange
    await pesquisar(browser.driver, 'existencias', loteZero.referencia);
    await esperarTexto(browser.driver, 'existencias-estado-pagina', '(1 registos)');

    // Act
    await clicar(browser.driver, 'existencias-abrir-localizacao');

    // Assert
    expect(await texto(browser.driver, 'existencias-so-quantidade-zero')).toContain(
      'quantidade zero',
    );
    expect(await existe(browser.driver, 'existencias-sem-registos')).toBe(false);
    expect((await linhas(browser.driver, 'existencias-tabela-localizacao'))[0]).toContain(
      loteZero.referencia,
    );
  });
});

describe('TC-ST-WEB-STK-005 — Pesquisa de existências sem resultados', () => {
  it('uma pesquisa sem correspondência mostra a indicação de ausência de resultados', async () => {
    // Arrange
    const termo = CENARIO.pesquisaSemResultados;

    // Act
    await pesquisar(browser.driver, 'existencias', termo);

    // Assert
    expect(await texto(browser.driver, 'existencias-sem-resultados')).toContain(
      'Não foram encontradas',
    );
    expect(await existe(browser.driver, 'existencias-tabela')).toBe(false);
  });
});
