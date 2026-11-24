// Testes de sistema da área do Licitador (F016, F017 e F019), contra a API real.
// Dados: e2e/dados/licitacoes.mts, preparados através da API por configuracao/seed-licitacoes.mts.
import type { WebDriver } from 'selenium-webdriver';
import { By } from 'selenium-webdriver';
import { beforeAll, describe, expect, it } from 'vitest';
import { semearLicitacoes, type LicitacoesCenario } from '../configuracao/seed-licitacoes.mts';
import { LICITACOES } from '../dados/licitacoes.mts';
import { prepararBrowser } from '../suporte/browser';
import {
  clicar,
  elemento,
  entrar,
  esperarTexto,
  existe,
  linhas,
  navegarSemRecarregar,
  texto,
  type PerfilTeste,
} from '../suporte/apoio';

const browser = prepararBrowser();
let cenario: LicitacoesCenario;

beforeAll(async () => {
  // O seed global já preparou as licitações: aqui só se obtêm os seus IDs.
  cenario = await semearLicitacoes();
});

async function abrir(perfil: PerfilTeste, caminho: string): Promise<void> {
  await entrar(browser.driver, perfil);
  await navegarSemRecarregar(browser.driver, caminho);
}

// Percorre todas as páginas da lista de licitações abertas e devolve os IDs mostrados.
async function idsDasLicitacoesAbertas(driver: WebDriver): Promise<string[]> {
  const ids: string[] = [];
  for (;;) {
    await elemento(driver, 'licitacoes-abertas-paginacao');
    const linhasDaPagina = await driver.findElements(
      By.css('[data-testid^="licitacoes-abertas-linha-"]'),
    );
    for (const linha of linhasDaPagina) {
      const testId = (await linha.getAttribute('data-testid')) ?? '';
      ids.push(testId.replace('licitacoes-abertas-linha-', ''));
    }
    const seguinte = await elemento(driver, 'licitacoes-abertas-seguinte');
    if (!(await seguinte.isEnabled())) return ids;
    const paginaAtual = await texto(driver, 'licitacoes-abertas-paginacao');
    await seguinte.click();
    await driver.wait(
      async () => {
        try {
          return (await texto(driver, 'licitacoes-abertas-paginacao')) !== paginaAtual;
        } catch {
          return false;
        }
      },
      15_000,
      'A página seguinte das licitações abertas não chegou a abrir.',
    );
  }
}

// Valor diferente em cada execução, para encontrar a proposta acabada de submeter.
function valorUnico(): { escrito: string; mostrado: string } {
  const euros = 100 + (Date.now() % 800);
  return { escrito: `${euros},37`, mostrado: `€ ${euros},37` };
}

describe('TC-ST-WEB-LIC-001 — Consulta de licitações abertas', () => {
  it('lista as licitações abertas, incluindo a de prazo terminado, e não lista a encerrada', async () => {
    // Arrange
    await entrar(browser.driver, 'licitador');

    // Act
    await clicar(browser.driver, 'menu-licitador-licitacoes');
    const ids = await idsDasLicitacoesAbertas(browser.driver);

    // Assert
    expect(ids).toContain(cenario.aberta);
    expect(ids).toContain(cenario.prazoTerminado);
    expect(ids).not.toContain(cenario.encerrada);
  });

  it('o detalhe de uma licitação encerrada não é mostrado', async () => {
    // Act
    await abrir('licitador', `/licitador/licitacoes/${cenario.encerrada}`);

    // Assert
    expect(await texto(browser.driver, 'detalhe-licitacao-nao-encontrada')).toContain(
      'A licitação não existe ou já foi encerrada.',
    );
    expect(await existe(browser.driver, 'detalhe-licitacao-apresentar-proposta')).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-002 — Submissão de proposta', () => {
  it('submete a proposta na licitação aberta, sem a poder alterar, e mostra-a como pendente', async () => {
    // Arrange
    const valor = valorUnico();
    await abrir('licitador', `/licitador/licitacoes/${cenario.aberta}`);
    await esperarTexto(browser.driver, 'detalhe-licitacao-artigo', LICITACOES.aberta.artigo.nome);
    await clicar(browser.driver, 'detalhe-licitacao-apresentar-proposta');

    // Act
    await (await elemento(browser.driver, 'proposta-valor')).sendKeys(valor.escrito);
    await (await elemento(browser.driver, 'proposta-prazo')).sendKeys('12');
    await clicar(browser.driver, 'proposta-submeter');

    // Assert
    await esperarTexto(browser.driver, 'proposta-sucesso', valor.mostrado);
    expect(await texto(browser.driver, 'proposta-sucesso')).toContain('12 dias');
    expect(await browser.driver.findElement(By.css('body')).getText()).toContain(
      'A proposta já não pode ser alterada nem retirada.',
    );
    expect(await existe(browser.driver, 'proposta-submeter')).toBe(false);

    await clicar(browser.driver, 'proposta-ver-minhas');
    await elemento(browser.driver, 'minhas-propostas-tabela');
    const [maisRecente] = await linhas(browser.driver, 'minhas-propostas-tabela');
    expect(maisRecente).toContain(valor.mostrado);
    expect(maisRecente).toContain('12 dias');
    expect(maisRecente).toContain('Pendente');
  });
});

describe('TC-ST-WEB-LIC-003 — Validação do valor da proposta', () => {
  it.each([
    ['0', 'O valor total tem de ser maior do que 0.'],
    ['12,345', 'até 2 casas decimais'],
  ])('não submete o valor "%s"', async (valor, mensagem) => {
    // Arrange
    await abrir('licitador', `/licitador/licitacoes/${cenario.aberta}/proposta`);
    await elemento(browser.driver, 'proposta-licitacao');

    // Act
    await (await elemento(browser.driver, 'proposta-valor')).sendKeys(valor);
    await (await elemento(browser.driver, 'proposta-prazo')).sendKeys('5');
    await clicar(browser.driver, 'proposta-submeter');

    // Assert
    expect(await texto(browser.driver, 'proposta-valor-erro')).toContain(mensagem);
    expect(await existe(browser.driver, 'proposta-sucesso')).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-004 — Licitação com o prazo de submissão terminado', () => {
  it('o detalhe avisa que o prazo terminou e não oferece a apresentação de proposta', async () => {
    // Act
    await abrir('licitador', `/licitador/licitacoes/${cenario.prazoTerminado}`);

    // Assert
    expect(await texto(browser.driver, 'detalhe-licitacao-prazo-terminado')).toContain(
      'O prazo de submissão terminou.',
    );
    expect(await existe(browser.driver, 'detalhe-licitacao-apresentar-proposta')).toBe(false);
  });

  it('o formulário aberto pelo endereço fica bloqueado', async () => {
    // Act
    await abrir('licitador', `/licitador/licitacoes/${cenario.prazoTerminado}/proposta`);

    // Assert
    expect(await texto(browser.driver, 'proposta-bloqueio')).toContain(
      'O prazo de submissão terminou.',
    );
    expect(await (await elemento(browser.driver, 'proposta-submeter')).isEnabled()).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-005 — Proposta numa licitação encerrada', () => {
  it('o formulário aberto pelo endereço fica bloqueado', async () => {
    // Act
    await abrir('licitador', `/licitador/licitacoes/${cenario.encerrada}/proposta`);

    // Assert
    expect(await texto(browser.driver, 'proposta-bloqueio')).toContain(
      'A licitação não existe ou já foi encerrada.',
    );
    expect(await (await elemento(browser.driver, 'proposta-submeter')).isEnabled()).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-006 — Histórico das próprias propostas', () => {
  it('mostra o resultado das próprias propostas e nenhum dado de outro licitador', async () => {
    // Arrange
    const { selecionada, naoSelecionada, doLicitador } = LICITACOES.encerrada.propostas;
    const emEuros = (valor: string) => `€ ${valor.replace('.', ',')}`;
    await entrar(browser.driver, 'outroLicitador');

    // Act
    await clicar(browser.driver, 'menu-licitador-propostas');
    await elemento(browser.driver, 'minhas-propostas-tabela');
    const propostas = await linhas(browser.driver, 'minhas-propostas-tabela');

    // Assert
    const linhaSelecionada = propostas.find((l) => l.includes(emEuros(selecionada.valorTotal)));
    const linhaNaoSelecionada = propostas.find((l) =>
      l.includes(emEuros(naoSelecionada.valorTotal)),
    );
    expect(linhaSelecionada).toContain('Selecionada');
    expect(linhaSelecionada).not.toContain('Não selecionada');
    expect(linhaNaoSelecionada).toContain('Não selecionada');
    const ecra = await texto(browser.driver, 'minhas-propostas-tabela');
    expect(ecra).not.toContain(emEuros(doLicitador.valorTotal));
    expect(ecra).not.toContain('Participante');
  });
});
