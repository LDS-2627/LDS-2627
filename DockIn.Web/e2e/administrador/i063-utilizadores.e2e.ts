// I063 / F001 — testes de sistema Selenium contra a API real.
import { randomUUID } from 'node:crypto';
import { By, Key, until, WebDriver } from 'selenium-webdriver';
import { describe, expect, it } from 'vitest';
import { BASE_API, BASE_WEB, credenciais, type PerfilTeste } from '../configuracao/ambiente.mts';
import { prepararBrowser } from '../suporte/browser';
import {
  elemento,
  entrar,
  esperarEndereco,
  esperarTexto,
  existe,
  navegarSemRecarregar,
  submeterLogin,
  texto,
} from '../suporte/apoio';

const browser = prepararBrowser();

async function clicar(driver: WebDriver, testId: string): Promise<void> {
  const botao = await elemento(driver, testId);
  await driver.wait(until.elementIsEnabled(botao), 15_000);
  await driver.executeScript(
    "arguments[0].scrollIntoView({block: 'center', behavior: 'instant'});",
    botao,
  );
  await botao.click();
}

async function preencher(campo: string, valor: string): Promise<void> {
  const input = await elemento(browser.driver, 'utilizadores-' + campo);
  await input.sendKeys(Key.chord(Key.CONTROL, 'a'), Key.BACK_SPACE);
  await input.sendKeys(valor);
}

async function selecionar(campo: string, valor: string): Promise<void> {
  const select = await elemento(browser.driver, 'utilizadores-' + campo);
  await select.findElement(By.css('option[value="' + valor + '"]')).click();
}

async function abrirGestao(): Promise<void> {
  await entrar(browser.driver, 'administrador');
  await clicar(browser.driver, 'menu-administrador-utilizadores');
  await elemento(browser.driver, 'utilizadores-tabela');
}

async function criar(email: string, palavraPasse: string): Promise<void> {
  await clicar(browser.driver, 'utilizadores-novo');
  await preencher('nome', 'Conta I063');
  await preencher('email', email);
  await preencher('palavra-passe', palavraPasse);
  await selecionar('perfil-criacao', 'Licitador');
  await clicar(browser.driver, 'utilizadores-guardar');
  await esperarTexto(browser.driver, 'utilizadores-sucesso', 'Utilizador criado.');
}

async function api(metodo: string, caminho: string, token?: string, corpo?: unknown) {
  return fetch(BASE_API + '/' + caminho, {
    method: metodo,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: 'Bearer ' + token } : {}),
    },
    body: corpo === undefined ? undefined : JSON.stringify(corpo),
    signal: AbortSignal.timeout(15_000),
  });
}

async function tokenAdmin(): Promise<string> {
  const resposta = await api('POST', 'auth/sessoes', undefined, {
    ...credenciais('administrador'),
    plataforma: 'Web',
  });
  expect(resposta.status).toBe(200);
  return (await resposta.json()).accessToken as string;
}

// Cada cenário prepara uma conta própria através da API, sem depender de outro teste.
async function prepararConta(ativo = true) {
  const token = await tokenAdmin();
  const email = 'i063-' + randomUUID() + '@example.test';
  const palavraPasse = randomUUID();
  const resposta = await api('POST', 'utilizadores', token, {
    nome: 'Conta I063',
    email,
    palavraPasse,
    perfil: 'Licitador',
  });
  expect(resposta.status).toBe(201);
  const conta = (await resposta.json()) as { id: string };
  if (!ativo) {
    const alteracao = await api('PUT', 'utilizadores/' + conta.id + '/estado', token, { ativo });
    expect(alteracao.ok).toBe(true);
  }
  return { id: conta.id, email, palavraPasse, token };
}

async function procurarConta(email: string, estado = '') {
  await abrirGestao();
  await preencher('pesquisa', email);
  await selecionar('filtro-estado', estado);
  await clicar(browser.driver, 'utilizadores-consultar');
  await esperarTexto(browser.driver, 'utilizadores-tabela', email);
}

async function abrirConta(conta: { id: string; email: string }, estado = '') {
  await procurarConta(conta.email, estado);
  await clicar(browser.driver, 'utilizadores-abrir-' + conta.id);
  await elemento(browser.driver, 'utilizadores-estado-atual');
}

async function estadoLogin(email: string, palavraPasse: string): Promise<number> {
  const resposta = await api('POST', 'auth/sessoes', undefined, {
    email,
    palavraPasse,
    plataforma: 'Web',
  });
  if (resposta.ok) {
    const sessao = await resposta.json();
    await api('DELETE', 'auth/sessao', sessao.accessToken);
  }
  return resposta.status;
}

describe('Gestão de utilizadores — F001', () => {
  it.each<{ id: string; perfil: PerfilTeste; inicio: string }>([
    { id: 'TC-ST-WEB-UTI-001', perfil: 'gestor', inicio: '/gestor' },
    { id: 'TC-ST-WEB-UTI-002', perfil: 'licitador', inicio: '/licitador' },
  ])('$id — recusa a rota de gestão ao $perfil', async ({ perfil, inicio }) => {
    // Arrange
    await entrar(browser.driver, perfil);
    // Act
    await navegarSemRecarregar(browser.driver, '/administrador/utilizadores');
    // Assert
    await esperarEndereco(browser.driver, inicio);
    expect(await existe(browser.driver, 'utilizadores-tabela')).toBe(false);
    expect(await existe(browser.driver, 'menu-administrador-utilizadores')).toBe(false);
  });

  it.each<{ id: string; perfil: PerfilTeste }>([
    { id: 'TC-ST-WEB-UTI-003', perfil: 'gestor' },
    { id: 'TC-ST-WEB-UTI-004', perfil: 'licitador' },
  ])('$id — a API recusa a consulta de utilizadores ao $perfil', async ({ perfil }) => {
    // Arrange
    const login = await api('POST', 'auth/sessoes', undefined, {
      ...credenciais(perfil),
      plataforma: 'Web',
    });
    const token = (await login.json()).accessToken as string;
    // Act
    const resposta = await api('GET', 'utilizadores', token);
    // Assert
    expect(resposta.status).toBe(403);
  });

  it('TC-ST-WEB-UTI-005 — encaminha um visitante para o login', async () => {
    // Arrange — o browser inicia sem sessão.
    // Act
    await browser.driver.get(BASE_WEB + '/administrador/utilizadores');
    // Assert
    await esperarEndereco(browser.driver, '/login');
    expect(await existe(browser.driver, 'utilizadores-tabela')).toBe(false);
  });

  it('TC-ST-WEB-UTI-006 — a API recusa a consulta de utilizadores sem sessão', async () => {
    // Arrange — o pedido não contém token.
    // Act
    const resposta = await api('GET', 'utilizadores');
    // Assert
    expect(resposta.status).toBe(401);
  });

  it('TC-ST-WEB-UTI-007 — recusa a sessão Web do Operador', async () => {
    // Arrange
    const conta = credenciais('operador');
    await browser.driver.get(BASE_WEB + '/login');
    // Act
    await submeterLogin(browser.driver, conta.email, conta.palavraPasse);
    // Assert
    await elemento(browser.driver, 'mensagem-erro');
    await esperarEndereco(browser.driver, '/login');
    expect(await existe(browser.driver, 'menu-administrador-utilizadores')).toBe(false);
  });

  it('TC-ST-WEB-UTI-008 — cria uma conta com um único perfil e oculta as credenciais', async () => {
    // Arrange
    const email = 'i063-' + randomUUID() + '@example.test';
    const palavraPasse = randomUUID();
    const token = await tokenAdmin();
    await abrirGestao();
    // Act
    await criar(email, palavraPasse);
    // Assert
    expect(await existe(browser.driver, 'utilizadores-palavra-passe')).toBe(false);
    const resposta = await api('GET', 'utilizadores?pesquisa=' + encodeURIComponent(email), token);
    const pagina = await resposta.json();
    expect(pagina.itens).toHaveLength(1);
    const conta = pagina.itens[0];
    expect(conta).toMatchObject({ nome: 'Conta I063', email, perfil: 'Licitador', ativo: true });
    expect(typeof conta.id).toBe('string');
    expect(Object.keys(conta).sort()).toEqual(['ativo', 'email', 'id', 'nome', 'perfil']);
    expect(JSON.stringify(conta)).not.toContain(palavraPasse);
  });

  it('TC-ST-WEB-UTI-009 — consulta uma conta inativa conservando os seus dados', async () => {
    // Arrange
    const conta = await prepararConta(false);
    await procurarConta(conta.email, 'inativo');
    // Act
    await clicar(browser.driver, 'utilizadores-abrir-' + conta.id);
    // Assert
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Inativo');
    expect(await (await elemento(browser.driver, 'utilizadores-email')).getAttribute('value')).toBe(
      conta.email,
    );
    expect(await existe(browser.driver, 'utilizadores-palavra-passe')).toBe(false);
  });

  it('TC-ST-WEB-UTI-010 — atualiza os dados de uma conta', async () => {
    // Arrange
    const conta = await prepararConta();
    await abrirConta(conta);
    await preencher('nome', 'Conta I063 atualizada');
    // Act
    await clicar(browser.driver, 'utilizadores-guardar');
    // Assert
    await esperarTexto(browser.driver, 'utilizadores-sucesso', 'Dados atualizados.');
    const resposta = await api('GET', 'utilizadores/' + conta.id, conta.token);
    expect(await resposta.json()).toMatchObject({
      id: conta.id,
      nome: 'Conta I063 atualizada',
      email: conta.email,
    });
  });

  it.each([
    { id: 'TC-ST-WEB-UTI-011', inicial: 'Licitador', novo: 'Operador' },
    { id: 'TC-ST-WEB-UTI-012', inicial: 'Operador', novo: 'Licitador' },
  ])('$id — substitui o perfil $inicial por $novo', async ({ inicial, novo }) => {
    // Arrange
    const conta = await prepararConta();
    const preparacao = await api('PUT', 'utilizadores/' + conta.id + '/perfil', conta.token, {
      perfil: inicial,
    });
    expect(preparacao.ok).toBe(true);
    await abrirConta(conta);
    await selecionar('perfil', novo);
    // Act
    await clicar(browser.driver, 'utilizadores-guardar-perfil');
    // Assert
    await esperarTexto(browser.driver, 'utilizadores-perfil-atual', novo);
    const resposta = await api('GET', 'utilizadores/' + conta.id, conta.token);
    expect(await resposta.json()).toMatchObject({ id: conta.id, perfil: novo });
  });

  it('TC-ST-WEB-UTI-013 — desativa a conta sem apagar o registo e impede o login', async () => {
    // Arrange
    const conta = await prepararConta();
    await abrirConta(conta);
    await clicar(browser.driver, 'utilizadores-alterar-estado');
    // Act
    await clicar(browser.driver, 'utilizadores-confirmar-estado');
    // Assert
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Inativo');
    const resposta = await api('GET', 'utilizadores/' + conta.id, conta.token);
    expect(await resposta.json()).toMatchObject({ id: conta.id, email: conta.email, ativo: false });
    expect(await estadoLogin(conta.email, conta.palavraPasse)).toBe(403);
  });

  it('TC-ST-WEB-UTI-014 — reativa o mesmo registo e permite novamente o login', async () => {
    // Arrange
    const conta = await prepararConta(false);
    await abrirConta(conta, 'inativo');
    await clicar(browser.driver, 'utilizadores-alterar-estado');
    // Act
    await clicar(browser.driver, 'utilizadores-confirmar-estado');
    // Assert
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Ativo');
    const resposta = await api('GET', 'utilizadores/' + conta.id, conta.token);
    expect(await resposta.json()).toMatchObject({ id: conta.id, ativo: true });
    expect(await estadoLogin(conta.email, conta.palavraPasse)).toBe(200);
  });

  it('TC-ST-WEB-UTI-015 — apresenta o erro de email repetido na edição', async () => {
    // Arrange
    const conta = await prepararConta();
    await abrirConta(conta);
    await preencher('email', credenciais('administrador').email);
    // Act
    await clicar(browser.driver, 'utilizadores-guardar');
    // Assert
    await esperarTexto(browser.driver, 'mensagem-erro', 'Já existe um utilizador com este email.');
    const resposta = await api('GET', 'utilizadores/' + conta.id, conta.token);
    expect(await resposta.json()).toMatchObject({ id: conta.id, email: conta.email });
  });

  it('TC-ST-WEB-UTI-016 — recusa email repetido na criação e limpa a palavra-passe', async () => {
    // Arrange
    const conta = await prepararConta();
    await abrirGestao();
    await clicar(browser.driver, 'utilizadores-novo');
    await preencher('nome', 'Duplicado I063');
    await preencher('email', conta.email);
    await preencher('palavra-passe', randomUUID());
    // Act
    await clicar(browser.driver, 'utilizadores-guardar');
    // Assert
    await esperarTexto(browser.driver, 'mensagem-erro', 'Já existe um utilizador com este email.');
    expect(
      await (await elemento(browser.driver, 'utilizadores-palavra-passe')).getAttribute('value'),
    ).toBe('');
    const lista = await api(
      'GET',
      'utilizadores?pesquisa=' + encodeURIComponent(conta.email),
      conta.token,
    );
    expect((await lista.json()).itens).toHaveLength(1);
    expect(await texto(browser.driver, 'mensagem-erro')).not.toContain('hash');
  });

  it('TC-ST-WEB-UTI-017 — oculta a palavra-passe durante o preenchimento', async () => {
    // Arrange
    await abrirGestao();
    await clicar(browser.driver, 'utilizadores-novo');
    // Act
    await preencher('palavra-passe', randomUUID());
    // Assert
    expect(
      await (await elemento(browser.driver, 'utilizadores-palavra-passe')).getAttribute('type'),
    ).toBe('password');
  });
});
