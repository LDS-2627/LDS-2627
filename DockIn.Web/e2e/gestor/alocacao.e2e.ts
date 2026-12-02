// Testes de sistema da alocação de stock pelo Gestor de Stock (F006, ecrã W-GS-03).
// Dados: e2e/dados/cenario.mts. A origem E2E-B1 tem 50 unidades do lote PAL-E2E-01 e o destino
// E2E-B2 é reposto a zero pelo seed antes de cada execução, por isso as quantidades são conhecidas.
// O conflito de versão (409) não se consegue provocar contra a API real: fica coberto pelos
// testes unitários do componente (TC-UT-WEB-STK-007).
import { beforeEach, describe, expect, it } from 'vitest';
import { type WebDriver } from 'selenium-webdriver';
import { CENARIO, EXISTENCIAS } from '../dados/cenario.mts';
import { prepararBrowser } from '../suporte/browser';
import {
  clicar,
  elemento,
  entrar,
  esperarEndereco,
  esperarTexto,
  existe,
  guardarCaptura,
  linhas,
  navegarSemRecarregar,
  pesquisar,
  texto,
  type PerfilTeste,
} from '../suporte/apoio';

const browser = prepararBrowser();

const ORIGEM = CENARIO.localizacoes.origemAlocacao;
const DESTINO = CENARIO.destinoAlocacao;
const loteAlocacao = EXISTENCIAS.find((e) => e.localizacao === 'origemAlocacao')!;
// Lote do cenário das existências, usado só nas recusas (nunca chega a ser alocado).
const loteRecusa = EXISTENCIAS.find((e) => e.referencia === 'CX-E2E-01')!;

async function abrirAlocacao(driver: WebDriver): Promise<void> {
  await entrar(driver, 'gestor');
  await clicar(driver, 'menu-gestor-alocacao');
  await elemento(driver, 'existencias-tabela');
}

// Pesquisa a existência de origem (tem de ficar uma só linha) e carrega em Alocar.
async function escolherOrigem(driver: WebDriver, termo: string): Promise<void> {
  await pesquisar(driver, 'existencias', termo);
  await esperarTexto(driver, 'existencias-estado-pagina', '(1 registos)');
  await clicar(driver, 'existencias-alocar');
  await elemento(driver, 'alocacao-destinos');
}

// Cada botão "Escolher" tem o código da localização no testid (ex.: alocacao-escolher-destino-E2E-B2).
async function escolherDestino(driver: WebDriver, codigo: string): Promise<void> {
  await clicar(driver, `alocacao-escolher-destino-${codigo}`);
  await esperarTexto(driver, 'alocacao-destino-escolhido', codigo);
}

async function escrever(driver: WebDriver, testId: string, valor: string): Promise<void> {
  const caixa = await elemento(driver, testId);
  await caixa.clear();
  await caixa.sendKeys(valor);
}

describe('TC-ST-WEB-ACC-008 — Ecrã de alocação reservado ao Gestor de Stock', () => {
  it.each<{ perfil: PerfilTeste; inicio: string }>([
    { perfil: 'administrador', inicio: '/administrador' },
    { perfil: 'licitador', inicio: '/licitador' },
  ])(
    'o $perfil é reencaminhado de /gestor/alocacao para a sua página inicial',
    async ({ perfil, inicio }) => {
      // Arrange
      await entrar(browser.driver, perfil);

      // Act
      await navegarSemRecarregar(browser.driver, '/gestor/alocacao');

      // Assert
      await esperarEndereco(browser.driver, inicio);
      expect(await existe(browser.driver, 'menu-gestor-alocacao')).toBe(false);
    },
  );

  it('o gestor de stock abre a alocação pelo menu', async () => {
    // Arrange — a sessão do Gestor é feita dentro de abrirAlocacao

    // Act
    await abrirAlocacao(browser.driver);

    // Assert
    await esperarEndereco(browser.driver, '/gestor/alocacao');
    expect(await existe(browser.driver, 'alocacao-instrucao-origem')).toBe(true);
  });
});

describe('TC-ST-WEB-STK-013 — Destinos possíveis de uma alocação', () => {
  beforeEach(async () => {
    await abrirAlocacao(browser.driver);
  });

  it('mostra as localizações ativas do armazém do lote, sem a localização de origem', async () => {
    // Arrange
    const outrasDoArmazem = [...Object.values(CENARIO.localizacoes), DESTINO].filter(
      (codigo) => codigo !== ORIGEM,
    );

    // Act
    await escolherOrigem(browser.driver, ORIGEM);

    // Assert
    const codigos = (await linhas(browser.driver, 'alocacao-destinos')).map(
      (linha) => linha.split(/\s+/)[0],
    );
    expect(codigos).not.toContain(ORIGEM);
    expect(codigos).toEqual(expect.arrayContaining(outrasDoArmazem));
    expect(await texto(browser.driver, 'alocacao-origem-disponivel')).toContain(
      `${loteAlocacao.quantidade} Unidade`,
    );
  });
});

describe('TC-ST-WEB-STK-014 — Recusa de quantidades fora dos limites', () => {
  beforeEach(async () => {
    await abrirAlocacao(browser.driver);
  });

  it.each<[string, string]>([
    ['0', 'A quantidade a alocar tem de ser superior a 0.'],
    [
      String(Number(loteRecusa.quantidade) + 1),
      `A quantidade não pode exceder a disponível na origem (${loteRecusa.quantidade} Unidade).`,
    ],
  ])(
    'a quantidade "%s" é recusada e o botão Alocar fica desativado',
    async (quantidade, mensagem) => {
      // Arrange
      await escolherOrigem(browser.driver, loteRecusa.referencia);
      await escolherDestino(browser.driver, CENARIO.localizacoes.aZero);

      // Act
      await escrever(browser.driver, 'alocacao-quantidade', quantidade);

      // Assert
      await esperarTexto(browser.driver, 'alocacao-quantidade-erro', mensagem);
      expect(await (await elemento(browser.driver, 'alocacao-submeter')).isEnabled()).toBe(false);
    },
  );
});

describe('TC-ST-WEB-STK-015 — Alocação com sucesso', () => {
  beforeEach(async () => {
    await abrirAlocacao(browser.driver);
  });

  // É a única alocação de cada execução: o seed deixa 50 na origem e 0 no destino.
  it('aloca 5 unidades, mostra as quantidades devolvidas pela API e uma nova consulta confirma o destino', async () => {
    // Arrange
    const restoNaOrigem = `${Number(loteAlocacao.quantidade) - 5} Unidade`;
    await escolherOrigem(browser.driver, ORIGEM);
    await escolherDestino(browser.driver, DESTINO);
    await escrever(browser.driver, 'alocacao-quantidade', '5');

    // Act
    await clicar(browser.driver, 'alocacao-submeter');

    // Assert
    await esperarTexto(browser.driver, 'alocacao-sucesso', loteAlocacao.referencia);
    const origem = await texto(browser.driver, 'alocacao-resultado-origem');
    const destino = await texto(browser.driver, 'alocacao-resultado-destino');
    expect(origem).toContain(ORIGEM);
    expect(origem).toContain(restoNaOrigem);
    expect(destino).toContain(DESTINO);
    expect(destino).toMatch(/\b5 Unidade/);
    // Evidência do fluxo contra a API real, pedida na conclusão da funcionalidade.
    await guardarCaptura(browser.driver, 'evidencia-alocacao-com-sucesso');

    // Nova consulta: o destino tem agora o lote com a quantidade alocada.
    await clicar(browser.driver, 'alocacao-nova');
    await pesquisar(browser.driver, 'existencias', DESTINO);
    await esperarTexto(browser.driver, 'existencias-estado-pagina', '(1 registos)');
    const [linha] = await linhas(browser.driver, 'existencias-tabela');
    expect(linha).toContain(loteAlocacao.referencia);
    expect(linha).toMatch(/\b5 Unidade/);
  });
});
