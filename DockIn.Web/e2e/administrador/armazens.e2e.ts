// Testes de sistema da gestão de armazéns pelo Administrador (I060, F002, ecrã W-ADM-03).
// Correm contra a API real. Cada teste cria o seu próprio armazém, com nome único, para não
// mexer no "Armazém E2E" do cenário fixo (e2e/dados/cenario.mts), que tem de ficar ativo.
// Os armazéns não se apagam (inativar não elimina registos), por isso ficam na base de dados.
import { beforeEach, describe, expect, it } from 'vitest';
import type { WebDriver } from 'selenium-webdriver';
import { prepararBrowser } from '../suporte/browser';
import {
  clicar,
  elemento,
  entrar,
  esperarEndereco,
  esperarTexto,
  existe,
  linhas,
  navegarSemRecarregar,
  pesquisar,
  texto,
  type PerfilTeste,
} from '../suporte/apoio';

const browser = prepararBrowser();

function nomeUnico(prefixo: string): string {
  return `${prefixo} ${Date.now()}`;
}

async function abrirArmazens(driver: WebDriver): Promise<void> {
  await entrar(driver, 'administrador');
  await clicar(driver, 'menu-administrador-armazens');
  await elemento(driver, 'armazens-tabela');
}

async function escrever(driver: WebDriver, testId: string, valor: string): Promise<void> {
  const caixa = await elemento(driver, testId);
  await caixa.clear();
  await caixa.sendKeys(valor);
}

// Cria um armazém pelo formulário e espera pela confirmação da API.
async function criarArmazem(driver: WebDriver, nome: string, descricao: string): Promise<void> {
  await clicar(driver, 'armazens-criar');
  await escrever(driver, 'formulario-armazem-nome', nome);
  await escrever(driver, 'formulario-armazem-descricao', descricao);
  await clicar(driver, 'formulario-armazem-guardar');
  await esperarTexto(driver, 'armazens-sucesso', `Armazém ${nome} criado.`);
}

// Filtra a lista pelo nome único, para ficar só a linha desse armazém.
async function mostrarSo(driver: WebDriver, nome: string): Promise<string> {
  await pesquisar(driver, 'armazens', nome);
  await esperarTexto(driver, 'armazens-estado-pagina', '(1 registos)');
  const [linha] = await linhas(driver, 'armazens-tabela');
  return linha;
}

describe('TC-ST-WEB-ARM-001 — Criar e editar um armazém', () => {
  beforeEach(async () => {
    await abrirArmazens(browser.driver);
  });

  it('o armazém criado aparece na lista como ativo', async () => {
    // Arrange
    const nome = nomeUnico('Armazém Teste Criar');

    // Act
    await criarArmazem(browser.driver, nome, 'Zona norte');

    // Assert
    const linha = await mostrarSo(browser.driver, nome);
    expect(linha).toContain(nome);
    expect(linha).toContain('Zona norte');
    expect(linha).toContain('Ativo');
  });

  it('a edição altera o nome e a descrição do armazém', async () => {
    // Arrange
    const nome = nomeUnico('Armazém Teste Editar');
    const novoNome = `${nome} B`;
    await criarArmazem(browser.driver, nome, 'Zona sul');
    await mostrarSo(browser.driver, nome);

    // Act
    await clicar(browser.driver, 'armazem-editar');
    await escrever(browser.driver, 'formulario-armazem-nome', novoNome);
    await escrever(browser.driver, 'formulario-armazem-descricao', 'Zona sul, piso 1');
    await clicar(browser.driver, 'formulario-armazem-guardar');
    await esperarTexto(browser.driver, 'armazens-sucesso', `Armazém ${novoNome} atualizado.`);

    // Assert
    const linha = await mostrarSo(browser.driver, novoNome);
    expect(linha).toContain('Zona sul, piso 1');
  });
});

describe('TC-ST-WEB-ARM-002 — Inativar e reativar um armazém sem o apagar', () => {
  beforeEach(async () => {
    await abrirArmazens(browser.driver);
  });

  it('o armazém inativado continua na lista, identificado, e pode ser reativado', async () => {
    // Arrange
    const nome = nomeUnico('Armazém Teste Estado');
    await criarArmazem(browser.driver, nome, 'Zona este');
    await mostrarSo(browser.driver, nome);

    // Act — inativar, com confirmação
    await clicar(browser.driver, 'armazem-alterar-estado');
    expect(await texto(browser.driver, 'armazens-confirmar-estado')).toContain('não são apagados');
    await clicar(browser.driver, 'armazens-confirmar');
    await esperarTexto(browser.driver, 'armazens-sucesso', `Armazém ${nome} inativado.`);

    // Assert — continua na lista, marcado como inativo
    let linha = await mostrarSo(browser.driver, nome);
    expect(linha).toContain(nome);
    expect(linha).toContain('Inativo');

    // Act — reativar
    await clicar(browser.driver, 'armazem-alterar-estado');
    await clicar(browser.driver, 'armazens-confirmar');
    await esperarTexto(browser.driver, 'armazens-sucesso', `Armazém ${nome} reativado.`);

    // Assert
    linha = await mostrarSo(browser.driver, nome);
    expect(linha).toContain('Ativo');
  });

  it('cancelar a confirmação não altera o estado', async () => {
    // Arrange
    const nome = nomeUnico('Armazém Teste Cancelar');
    await criarArmazem(browser.driver, nome, 'Zona oeste');
    await mostrarSo(browser.driver, nome);

    // Act
    await clicar(browser.driver, 'armazem-alterar-estado');
    await clicar(browser.driver, 'armazens-cancelar-estado');

    // Assert — o ecrã é redesenhado depois do clique: esperar que o aviso desapareça
    await browser.driver.wait(
      async () => !(await existe(browser.driver, 'armazens-confirmar-estado')),
      15_000,
      'O aviso de confirmação não fechou.',
    );
    const linha = await mostrarSo(browser.driver, nome);
    expect(linha).toContain('Ativo');
  });
});

describe('TC-ST-WEB-ARM-003 — Gestão de armazéns reservada ao Administrador', () => {
  it.each<{ perfil: PerfilTeste; inicio: string }>([
    { perfil: 'gestor', inicio: '/gestor' },
    { perfil: 'licitador', inicio: '/licitador' },
  ])('o $perfil é reencaminhado para a sua página inicial', async ({ perfil, inicio }) => {
    // Arrange
    await entrar(browser.driver, perfil);

    // Act
    await navegarSemRecarregar(browser.driver, '/administrador/armazens');

    // Assert
    await esperarEndereco(browser.driver, inicio);
    expect(await existe(browser.driver, 'menu-administrador-armazens')).toBe(false);
    expect(await existe(browser.driver, 'armazens-tabela')).toBe(false);
  });
});
