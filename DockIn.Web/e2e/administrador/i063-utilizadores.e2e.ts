// I063 / F001 — testes de sistema Selenium contra a API real.
import { randomUUID } from 'node:crypto';
import { By, Key, until, WebDriver } from 'selenium-webdriver';
import { describe, expect, it } from 'vitest';
import { BASE_API, BASE_WEB, credenciais, type PerfilTeste } from '../configuracao/ambiente.mts';
import { prepararBrowser } from '../suporte/browser';
import {
  guardarCaptura,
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
  expect(
    await (await elemento(browser.driver, 'utilizadores-palavra-passe')).getAttribute('type'),
  ).toBe('password');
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

describe('TC-ST-WEB-ACC-006 — Gestão de utilizadores reservada ao Administrador', () => {
  it.each<{ perfil: PerfilTeste; inicio: string }>([
    { perfil: 'gestor', inicio: '/gestor' },
    { perfil: 'licitador', inicio: '/licitador' },
  ])('recusa o acesso direto e esconde o menu ao $perfil', async ({ perfil, inicio }) => {
    // Arrange — sessão de um perfil sem permissão para gerir utilizadores
    await entrar(browser.driver, perfil);
    // Assert — a navegação não disponibiliza a área de administração
    expect(await existe(browser.driver, 'menu-administrador-utilizadores')).toBe(false);

    // Act — tentativa de acesso direto à rota
    await navegarSemRecarregar(browser.driver, '/administrador/utilizadores');
    // Assert
    await esperarEndereco(browser.driver, inicio);
    expect(await existe(browser.driver, 'utilizadores-tabela')).toBe(false);
    // Act — tentativa de acesso direto à API com o mesmo perfil
    const login = await api('POST', 'auth/sessoes', undefined, {
      ...credenciais(perfil),
      plataforma: 'Web',
    });
    const token = (await login.json()).accessToken as string;
    // Assert
    expect((await api('GET', 'utilizadores', token)).status).toBe(403);
  });
});

describe('TC-ST-WEB-ACC-007 — Gestão de utilizadores recusada a visitantes e ao Operador', () => {
  it('recusa visitantes e o Operador na Web', async () => {
    // Arrange — browser sem sessão e credenciais de uma conta de Operador
    const conta = credenciais('operador');

    // Act — acesso de um visitante à gestão de utilizadores
    await browser.driver.get(BASE_WEB + '/administrador/utilizadores');
    // Assert
    await esperarEndereco(browser.driver, '/login');
    expect((await api('GET', 'utilizadores')).status).toBe(401);

    // Act — tentativa de iniciar sessão Web como Operador
    await submeterLogin(browser.driver, conta.email, conta.palavraPasse);
    // Assert
    await elemento(browser.driver, 'mensagem-erro');
    expect(await existe(browser.driver, 'menu-administrador-utilizadores')).toBe(false);
    await esperarEndereco(browser.driver, '/login');
  });
});

describe('TC-ST-WEB-ACC-008 — Ciclo de gestão de uma conta de utilizador', () => {
  it('cria, consulta, atualiza, atribui um perfil, desativa sem apagar e reativa uma conta', async () => {
    // Arrange — conta nova e sessão de Administrador
    const email = 'i063-' + randomUUID() + '@example.test';
    const palavraPasse = randomUUID();
    const token = await tokenAdmin();
    await abrirGestao();

    // Act — criação, atualização e atribuição de um único perfil
    await criar(email, palavraPasse);
    // Assert — a consulta não apresenta a palavra-passe
    expect(await existe(browser.driver, 'utilizadores-palavra-passe')).toBe(false);

    // Act
    await preencher('nome', 'Conta I063 atualizada');
    await clicar(browser.driver, 'utilizadores-guardar');
    await esperarTexto(browser.driver, 'utilizadores-sucesso', 'Dados atualizados.');
    await selecionar('perfil', 'Operador');
    await clicar(browser.driver, 'utilizadores-guardar-perfil');
    await esperarTexto(browser.driver, 'utilizadores-perfil-atual', 'Operador');
    await selecionar('perfil', 'Licitador');
    await clicar(browser.driver, 'utilizadores-guardar-perfil');
    await esperarTexto(browser.driver, 'utilizadores-perfil-atual', 'Licitador');
    await clicar(browser.driver, 'utilizadores-alterar-estado');
    await clicar(browser.driver, 'utilizadores-confirmar-estado');
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Inativo');

    // Assert — a desativação conserva a conta e impede a autenticação
    const resposta = await api('GET', 'utilizadores?pesquisa=' + encodeURIComponent(email), token);
    const pagina = await resposta.json();
    expect(pagina.itens).toHaveLength(1);
    const conta = pagina.itens[0];
    expect(conta).toMatchObject({
      nome: 'Conta I063 atualizada',
      email,
      perfil: 'Licitador',
      ativo: false,
    });
    expect(typeof conta.id).toBe('string');
    expect(Object.keys(conta).sort()).toEqual(['ativo', 'email', 'id', 'nome', 'perfil']);
    expect(JSON.stringify(conta)).not.toContain(palavraPasse);
    expect(
      (await api('POST', 'auth/sessoes', undefined, { email, palavraPasse, plataforma: 'Web' }))
        .status,
    ).toBe(403);

    // Act — consulta da conta inativa e reativação
    await clicar(browser.driver, 'utilizadores-voltar');
    await preencher('pesquisa', email);
    await selecionar('filtro-estado', 'inativo');
    await clicar(browser.driver, 'utilizadores-consultar');
    await esperarTexto(browser.driver, 'utilizadores-tabela', email);
    await clicar(browser.driver, 'utilizadores-abrir-' + conta.id);
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Inativo');
    await clicar(browser.driver, 'utilizadores-alterar-estado');
    await clicar(browser.driver, 'utilizadores-confirmar-estado');
    await esperarTexto(browser.driver, 'utilizadores-estado-atual', 'Ativo');
    await guardarCaptura(browser.driver, 'I063-gestao-utilizadores');
    // Assert — o mesmo registo fica ativo e pode voltar a autenticar-se
    const reativada = await api('GET', 'utilizadores/' + conta.id, token);
    expect(await reativada.json()).toMatchObject({ id: conta.id, ativo: true });
    const login = await api('POST', 'auth/sessoes', undefined, {
      email,
      palavraPasse,
      plataforma: 'Web',
    });
    expect(login.status).toBe(200);
    const sessao = await login.json();
    await api('DELETE', 'auth/sessao', sessao.accessToken);
  });
});

describe('TC-ST-WEB-ACC-009 — Email repetido na gestão de utilizadores', () => {
  it('mostra a mensagem da API para email repetido na criação e na edição', async () => {
    // Arrange — uma conta existente com email único
    const email = 'i063-duplicado-' + randomUUID() + '@example.test';
    await abrirGestao();
    await criar(email, randomUUID());

    // Act — edição com o email de outra conta existente
    await preencher('email', credenciais('administrador').email);
    await clicar(browser.driver, 'utilizadores-guardar');
    // Assert — mensagem recebida da API
    await esperarTexto(browser.driver, 'mensagem-erro', 'Já existe um utilizador com este email.');

    // Act — criação de outra conta com o mesmo email
    await clicar(browser.driver, 'utilizadores-voltar');
    await clicar(browser.driver, 'utilizadores-novo');
    await preencher('nome', 'Duplicado I063');
    await preencher('email', email);
    await preencher('palavra-passe', randomUUID());
    await clicar(browser.driver, 'utilizadores-guardar');
    // Assert — mensagem recebida da API
    await esperarTexto(browser.driver, 'mensagem-erro', 'Já existe um utilizador com este email.');
    expect(
      await (await elemento(browser.driver, 'utilizadores-palavra-passe')).getAttribute('value'),
    ).toBe('');
    // Assert — não foi criada uma conta duplicada nem expostas credenciais
    const token = await tokenAdmin();
    const lista = await api('GET', 'utilizadores?pesquisa=' + encodeURIComponent(email), token);
    expect((await lista.json()).itens).toHaveLength(1);
    expect(await texto(browser.driver, 'mensagem-erro')).not.toContain('hash');
  });
});
