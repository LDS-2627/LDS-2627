// Funções de apoio dos testes de sistema (plano de testes Web, secção 4.2):
// Chrome controlado pelo Selenium, elementos localizados por data-testid e esperas explícitas.
import { mkdir, writeFile } from 'node:fs/promises';
import { Builder, By, until, WebDriver, WebElement } from 'selenium-webdriver';
import { Options } from 'selenium-webdriver/chrome.js';
import { Options as OpcoesEdge } from 'selenium-webdriver/edge.js';
import { BASE_WEB, credenciais, type PerfilTeste } from '../configuracao/ambiente.mts';

export type { PerfilTeste } from '../configuracao/ambiente.mts';

const BASE = BASE_WEB;
const ESPERA = 15_000;

// Chrome headless por omissão (browser de referência do plano de testes).
// E2E_BROWSER=edge usa o Microsoft Edge; E2E_COM_JANELA=1 abre a janela para se ver o teste a correr.
export async function abrirBrowser(): Promise<WebDriver> {
  const argumentos = ['--window-size=1280,900'];
  if (process.env['E2E_COM_JANELA'] !== '1') {
    argumentos.push('--headless=new');
  }

  if (process.env['E2E_BROWSER'] === 'edge') {
    const opcoes = new OpcoesEdge();
    opcoes.addArguments(...argumentos);
    return new Builder().forBrowser('MicrosoftEdge').setEdgeOptions(opcoes).build();
  }

  const opcoes = new Options();
  opcoes.addArguments(...argumentos);
  return new Builder().forBrowser('chrome').setChromeOptions(opcoes).build();
}

function seletor(testId: string): By {
  return By.css(`[data-testid="${testId}"]`);
}

// Espera que o elemento exista e esteja visível.
export async function elemento(driver: WebDriver, testId: string): Promise<WebElement> {
  const encontrado = await driver.wait(
    until.elementLocated(seletor(testId)),
    ESPERA,
    `O elemento "${testId}" não apareceu.`,
  );
  return driver.wait(until.elementIsVisible(encontrado), ESPERA);
}

export async function existe(driver: WebDriver, testId: string): Promise<boolean> {
  return (await driver.findElements(seletor(testId))).length > 0;
}

// Espera que o elemento mostre o texto; volta a procurá-lo em cada tentativa porque o ecrã é redesenhado.
export async function esperarTexto(
  driver: WebDriver,
  testId: string,
  trecho: string,
): Promise<void> {
  await driver.wait(
    async () => {
      try {
        return (await driver.findElement(seletor(testId)).getText()).includes(trecho);
      } catch {
        return false;
      }
    },
    ESPERA,
    `O elemento "${testId}" não chegou a mostrar "${trecho}".`,
  );
}

export async function texto(driver: WebDriver, testId: string): Promise<string> {
  return (await elemento(driver, testId)).getText();
}

// Texto de cada linha do corpo de uma tabela.
export async function linhas(driver: WebDriver, tabelaTestId: string): Promise<string[]> {
  const celulas = await driver.findElements(By.css(`[data-testid="${tabelaTestId}"] tbody tr`));
  return Promise.all(celulas.map((linha) => linha.getText()));
}

export async function clicar(driver: WebDriver, testId: string): Promise<void> {
  await (await elemento(driver, testId)).click();
}

// Abre o ecrã de login, preenche as credenciais e carrega em Entrar, sem esperar pelo resultado.
export async function submeterLogin(
  driver: WebDriver,
  email: string,
  palavraPasse: string,
): Promise<void> {
  await driver.get(`${BASE}/login`);
  await (await elemento(driver, 'login-email')).sendKeys(email);
  await (await elemento(driver, 'login-palavra-passe')).sendKeys(palavraPasse);
  await clicar(driver, 'login-entrar');
}

// Inicia sessão com a conta de teste do perfil e espera pelo shell.
export async function entrar(driver: WebDriver, perfil: PerfilTeste): Promise<void> {
  const conta = credenciais(perfil);
  await submeterLogin(driver, conta.email, conta.palavraPasse);
  await elemento(driver, 'shell-terminar-sessao');
}

// Escreve na caixa de pesquisa do ecrã e carrega em Consultar.
export async function pesquisar(
  driver: WebDriver,
  ecra:
    | 'existencias'
    | 'artigos'
    | 'armazens'
    | 'catalogo'
    | 'alertas-validade'
    | 'alertas-stock-baixo',
  termo: string,
): Promise<void> {
  const caixa = await elemento(driver, `${ecra}-pesquisa`);
  await caixa.clear();
  await caixa.sendKeys(termo);
  await clicar(driver, `${ecra}-consultar`);
}

// A sessão só existe em memória: driver.get() recarregava a página e terminava-a.
// Muda o endereço sem recarregar, como se o utilizador o escrevesse com a aplicação aberta.
export async function navegarSemRecarregar(driver: WebDriver, caminho: string): Promise<void> {
  await driver.executeScript(
    "history.pushState({}, '', arguments[0]); window.dispatchEvent(new PopStateEvent('popstate'));",
    caminho,
  );
}

export async function esperarEndereco(driver: WebDriver, caminho: string): Promise<void> {
  await driver.wait(
    until.urlIs(`${BASE}${caminho}`),
    ESPERA,
    `O endereço não chegou a ser "${caminho}".`,
  );
}

// Captura de ecrã de um teste falhado, para o relatório de resultados (OF-M4-013).
export async function guardarCaptura(driver: WebDriver, nome: string): Promise<void> {
  await mkdir('e2e/resultados', { recursive: true });
  const ficheiro = nome.replace(/[^\p{L}\p{N}]+/gu, '-').slice(0, 120);
  await writeFile(`e2e/resultados/${ficheiro}.png`, await driver.takeScreenshot(), 'base64');
}
