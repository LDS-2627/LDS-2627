// F015/F017/F018 — API real; cenários independentes, com artigos/licitações próprios.
import { randomUUID } from 'node:crypto';
import { beforeEach, describe, expect, it } from 'vitest';
import { By, type WebDriver } from 'selenium-webdriver';
import { BASE_API, credenciais, type PerfilTeste } from '../configuracao/ambiente.mts';
import { prepararBrowser } from '../suporte/browser';
import {
  elemento,
  entrar,
  esperarEndereco,
  esperarTexto,
  existe,
  guardarCaptura,
  linhas,
  navegarSemRecarregar,
  texto,
} from '../suporte/apoio';

const browser = prepararBrowser();
// O scroll suave do Bootstrap pode terminar depois da tentativa de clique do WebDriver.
// Posiciona o elemento imediatamente e mantém um clique real (sem click() via JavaScript).
async function clicar(driver: WebDriver, id: string): Promise<void> {
  const alvo = await elemento(driver, id);
  await driver.executeScript(
    "arguments[0].scrollIntoView({ block: 'center', behavior: 'instant' });",
    alvo,
  );
  await driver.wait(() => alvo.isEnabled(), 15000);
  await alvo.click();
}
let gestor: string;
let admin: string;
let licitador: string;
interface Licitacao {
  id: string;
  estado: string;
  artigoId: string;
  quantidadePretendida: string;
  propostaSelecionadaId: string | null;
  justificacaoEncerramento: string | null;
  encerradaPorId: string | null;
  dataEncerramento: string | null;
}
interface Proposta {
  id: string;
  licitadorId: string;
}

async function resposta(
  metodo: string,
  rota: string,
  token: string,
  corpo?: unknown,
): Promise<Response> {
  return fetch(`${BASE_API}/${rota}`, {
    method: metodo,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: corpo === undefined ? undefined : JSON.stringify(corpo),
    signal: AbortSignal.timeout(30_000),
  });
}
async function pedido<T>(metodo: string, rota: string, token: string, corpo?: unknown): Promise<T> {
  const resultado = await resposta(metodo, rota, token, corpo);
  if (!resultado.ok)
    throw new Error(`${metodo} ${rota}: ${resultado.status} ${await resultado.text()}`);
  return resultado.json() as Promise<T>;
}
async function sessao(perfil: PerfilTeste): Promise<string> {
  const dados = await pedido<{ accessToken: string }>('POST', 'auth/sessoes', '', {
    ...credenciais(perfil),
    plataforma: 'Web',
  });
  return dados.accessToken;
}
async function outraConta(perfil: 'GestorStock' | 'Licitador'): Promise<string> {
  const email = `lic-${randomUUID()}@example.test`;
  const palavraPasse = credenciais('gestor').palavraPasse;
  await pedido('POST', 'utilizadores', admin, {
    nome: 'Conta independente LIC',
    email,
    palavraPasse,
    perfil,
  });
  const dados = await pedido<{ accessToken: string }>('POST', 'auth/sessoes', '', {
    email,
    palavraPasse,
    plataforma: 'Web',
  });
  return dados.accessToken;
}
async function artigo(unidade = 'Litro'): Promise<{ id: string; nome: string }> {
  return pedido('POST', 'catalogo/artigos', admin, {
    nome: `LIC-${randomUUID()}`,
    descricao: null,
    unidade,
    requerValidade: false,
    nivelMinimoStock: '0',
  });
}
async function novaLicitacao(): Promise<Licitacao> {
  const novo = await artigo();
  return pedido('POST', 'licitacoes', gestor, {
    artigoId: novo.id,
    quantidadePretendida: '2.125',
    prazoSubmissao: new Date(Date.now() + 86400000).toISOString(),
  });
}
async function proposta(id: string, token = licitador): Promise<Proposta> {
  return pedido('POST', `licitacoes/${id}/propostas`, token, {
    valorTotal: '125.50',
    prazoEntregaDias: 3,
  });
}
async function abrirDetalhe(id: string): Promise<void> {
  await entrar(browser.driver, 'gestor');
  await clicar(browser.driver, 'menu-gestor-licitacoes');
  await escrever('licitacao-id', id);
  await clicar(browser.driver, 'licitacao-consultar');
  await esperarTexto(browser.driver, 'licitacao-numero', id);
  await elemento(browser.driver, 'licitacao-propostas');
}
async function escrever(id: string, valor: string): Promise<void> {
  const caixa = await elemento(browser.driver, id);
  await caixa.clear();
  await caixa.sendKeys(valor);
}
async function preencherCriacao(nome: string, quantidade: string): Promise<void> {
  await entrar(browser.driver, 'gestor');
  await clicar(browser.driver, 'menu-gestor-licitacoes');
  await escrever('licitacao-pesquisa', nome);
  await clicar(browser.driver, 'licitacao-pesquisar');
  await esperarTexto(browser.driver, 'licitacao-artigos', nome);
  await clicar(browser.driver, 'licitacao-selecionar-artigo');
  await escrever('licitacao-quantidade', quantidade);
  // datetime-local depende da locale do SO: escreve a data e emite o evento normal do input.
  const prazo = await elemento(browser.driver, 'licitacao-prazo');
  await browser.driver.executeScript(
    "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('input', { bubbles: true }));",
    prazo,
    new Date(Date.now() + 86400000).toISOString().slice(0, 16),
  );
}
async function encerrar(): Promise<void> {
  await clicar(browser.driver, 'licitacao-encerrar');
  await clicar(browser.driver, 'encerramento-confirmar');
  await esperarTexto(browser.driver, 'licitacao-estado', 'Encerrado');
}
async function prepararVariasPropostas(id: string): Promise<void> {
  // Preparação: submissões independentes para verificar todas as páginas, não é lógica do teste.
  for (let i = 0; i < 11; i++) await proposta(id);
}
async function stock(): Promise<unknown> {
  return pedido('GET', 'inventario/stock?numeroPagina=1&tamanhoPagina=100', gestor);
}

beforeEach(async () => {
  [admin, gestor, licitador] = await Promise.all([
    sessao('administrador'),
    sessao('gestor'),
    sessao('licitador'),
  ]);
});

describe('TC-ST-WEB-LIC-001 — Criação de licitações (F015)', () => {
  it('recusa um prazo de submissão já ultrapassado', async () => {
    // Arrange
    const novo = await artigo();
    await preencherCriacao(novo.nome, '1');
    const prazo = await elemento(browser.driver, 'licitacao-prazo');
    await browser.driver.executeScript(
      "arguments[0].value = '2020-01-01T12:00'; arguments[0].dispatchEvent(new Event('input', { bubbles: true }));",
      prazo,
    );
    // Act
    await clicar(browser.driver, 'licitacao-criar');
    // Assert
    expect(await texto(browser.driver, 'licitacao-validacao')).toContain('futuras');
  });
  it.each(['Unidade', 'Caixa'])('recusa casas decimais de %s', async (unidade) => {
    // Arrange
    const novo = await artigo(unidade);
    await preencherCriacao(novo.nome, '1.125');
    // Act
    await clicar(browser.driver, 'licitacao-criar');
    // Assert
    expect(await texto(browser.driver, 'licitacao-validacao')).toContain(
      'não aceita casas decimais',
    );
  });
  it('cria uma licitação aberta com um único artigo e quantidade precisa', async () => {
    // Arrange
    const novo = await artigo();
    await preencherCriacao(novo.nome, '2.125');
    // Act
    await clicar(browser.driver, 'licitacao-criar');
    await esperarTexto(browser.driver, 'licitacao-estado', 'Aberto');
    // Assert
    const id = await texto(browser.driver, 'licitacao-numero');
    const criado = await pedido<Licitacao>('GET', `licitacoes/${id}`, gestor);
    expect(criado.artigoId).toBe(novo.id);
    expect(criado.quantidadePretendida).toBe('2.125');
    expect(criado.estado).toBe('Aberto');
    await guardarCaptura(browser.driver, 'I068-criacao');
  });
  it.each(['0', '-1', '1.0001'])('recusa a quantidade %s no formulário', async (quantidade) => {
    // Arrange
    const novo = await artigo();
    await preencherCriacao(novo.nome, quantidade);
    // Act
    await clicar(browser.driver, 'licitacao-criar');
    // Assert
    expect(await texto(browser.driver, 'licitacao-validacao')).not.toBe('');
    expect(await existe(browser.driver, 'licitacao-detalhe')).toBe(false);
  });
  it('apresenta a recusa da API se o artigo for desativado após a seleção', async () => {
    // Arrange
    const novo = await artigo();
    await preencherCriacao(novo.nome, '1');
    const desativacao = await resposta('PUT', `catalogo/artigos/${novo.id}/estado`, admin, {
      ativo: false,
    });
    expect(desativacao.ok).toBe(true);
    // Act
    await clicar(browser.driver, 'licitacao-criar');
    // Assert
    expect(await texto(browser.driver, 'mensagem-erro')).not.toBe('');
    expect(await existe(browser.driver, 'licitacao-detalhe')).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-002 — Consulta por ID e propostas (F017)', () => {
  it('um Gestor consulta uma licitação de outro Gestor e propostas de diferentes Licitadores', async () => {
    // Arrange
    const outroGestor = await outraConta('GestorStock');
    const outroLicitador = await outraConta('Licitador');
    const novo = await artigo();
    const criada = await pedido<Licitacao>('POST', 'licitacoes', outroGestor, {
      artigoId: novo.id,
      quantidadePretendida: '1',
      prazoSubmissao: new Date(Date.now() + 86400000).toISOString(),
    });
    const primeira = await proposta(criada.id);
    const segunda = await proposta(criada.id, outroLicitador);
    // Act
    await abrirDetalhe(criada.id);
    // Assert
    const tabela = await texto(browser.driver, 'licitacao-propostas');
    expect(tabela).toContain(`#${primeira.licitadorId}`);
    expect(tabela).toContain(`#${segunda.licitadorId}`);
    expect(await linhas(browser.driver, 'licitacao-propostas')).toHaveLength(2);
  });
  it('permite consultar a segunda página das propostas recebidas', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await prepararVariasPropostas(criada.id);
    await abrirDetalhe(criada.id);
    // Act
    await clicar(browser.driver, 'propostas-seguinte');
    await esperarTexto(browser.driver, 'propostas-pagina', 'Página 2');
    // Assert
    expect(await texto(browser.driver, 'propostas-pagina')).toContain('11 propostas');
    expect(await linhas(browser.driver, 'licitacao-propostas')).toHaveLength(1);
    await guardarCaptura(browser.driver, 'I068-propostas-paginadas');
  });
  it('mostra a recusa para um ID inexistente', async () => {
    // Arrange
    await entrar(browser.driver, 'gestor');
    await clicar(browser.driver, 'menu-gestor-licitacoes');
    await escrever('licitacao-id', '9223372036854775807');
    // Act
    await clicar(browser.driver, 'licitacao-consultar');
    // Assert
    expect(await texto(browser.driver, 'mensagem-erro')).not.toBe('');
    expect(await existe(browser.driver, 'licitacao-encerrar')).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-003 — Encerramento definitivo (F018)', () => {
  it('encerra com proposta da licitação, conserva auditoria e não altera stock', async () => {
    // Arrange
    const criada = await novaLicitacao();
    const recebida = await proposta(criada.id);
    const antes = await stock();
    await abrirDetalhe(criada.id);
    await clicar(browser.driver, 'proposta-selecionar');
    await escrever('encerramento-justificacao', 'Melhor prazo e valor total');
    // Act
    await encerrar();
    // Assert
    const resultado = await pedido<Licitacao>('GET', `licitacoes/${criada.id}`, gestor);
    expect(resultado.propostaSelecionadaId).toBe(recebida.id);
    expect(resultado.justificacaoEncerramento).toBe('Melhor prazo e valor total');
    expect(resultado.encerradaPorId).toBeTruthy();
    expect(resultado.dataEncerramento).toBeTruthy();
    expect(await stock()).toEqual(antes);
    expect(await existe(browser.driver, 'licitacao-encerrar')).toBe(false);
    await guardarCaptura(browser.driver, 'I068-encerramento-com-selecao');
  });
  it('encerra sem selecionar uma proposta e não altera stock', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await proposta(criada.id);
    const antes = await stock();
    await abrirDetalhe(criada.id);
    await escrever('encerramento-justificacao', 'Nenhuma proposta satisfaz as condições');
    // Act
    await encerrar();
    // Assert
    const resultado = await pedido<Licitacao>('GET', `licitacoes/${criada.id}`, gestor);
    expect(resultado.estado).toBe('Encerrado');
    expect(resultado.propostaSelecionadaId).toBeNull();
    expect(await stock()).toEqual(antes);
    await guardarCaptura(browser.driver, 'I068-encerramento-sem-selecao');
  });
  it('recusa encerrar sem justificação', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await abrirDetalhe(criada.id);
    // Act
    await clicar(browser.driver, 'licitacao-encerrar');
    // Assert
    expect(await texto(browser.driver, 'encerramento-validacao')).toContain('justificação');
    const resultado = await pedido<Licitacao>('GET', `licitacoes/${criada.id}`, gestor);
    expect(resultado.estado).toBe('Aberto');
  });
  it('mostra o conflito quando outro Gestor já encerrou a licitação', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await abrirDetalhe(criada.id);
    await escrever('encerramento-justificacao', 'Decisão local');
    await pedido('POST', `licitacoes/${criada.id}/encerramento`, gestor, {
      justificacao: 'Decisão anterior',
      propostaSelecionadaId: null,
    });
    await clicar(browser.driver, 'licitacao-encerrar');
    // Act
    await clicar(browser.driver, 'encerramento-confirmar');
    // Assert
    expect(await texto(browser.driver, 'mensagem-erro')).not.toBe('');
    expect(await existe(browser.driver, 'licitacao-sucesso')).toBe(false);
  });
  it('uma licitação encerrada não aceita novas propostas', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await abrirDetalhe(criada.id);
    await escrever('encerramento-justificacao', 'Encerramento definitivo');
    // Act
    await encerrar();
    // Assert — verifica a consequência no contrato real do Licitador
    const nova = await resposta('POST', `licitacoes/${criada.id}/propostas`, licitador, {
      valorTotal: '99.00',
      prazoEntregaDias: 2,
    });
    expect(nova.status).toBe(409);
    expect(await existe(browser.driver, 'licitacao-encerrar')).toBe(false);
  });
});

describe('TC-ST-WEB-LIC-004 — Acesso exclusivo do Gestor Web', () => {
  it.each(['administrador', 'licitador'] as const)('recusa navegação do %s', async (perfil) => {
    // Arrange
    await entrar(browser.driver, perfil);
    // Act
    await navegarSemRecarregar(browser.driver, '/gestor/licitacoes');
    await esperarEndereco(browser.driver, `/${perfil}`);
    // Assert
    expect(await existe(browser.driver, 'menu-gestor-licitacoes')).toBe(false);
    expect(await existe(browser.driver, 'licitacao-criar')).toBe(false);
  });
});

// F015–F018 (I095) — lista das licitações abertas no ecrã do Gestor de Stock.
// A API ordena as abertas pelo ID, por isso uma licitação acabada de criar fica na última página.
async function paginaDasAbertas(): Promise<string> {
  try {
    return await browser.driver
      .findElement(By.css('[data-testid="gestor-abertas-paginacao"]'))
      .getText();
  } catch {
    return '';
  }
}
// Abre o ecrã das licitações e percorre as páginas da lista até encontrar a licitação.
async function procurarNasAbertas(id: string): Promise<boolean> {
  await entrar(browser.driver, 'gestor');
  await clicar(browser.driver, 'menu-gestor-licitacoes');
  await elemento(browser.driver, 'gestor-abertas-paginacao');
  for (;;) {
    if (await existe(browser.driver, `gestor-abertas-linha-${id}`)) return true;
    const seguinte = await elemento(browser.driver, 'gestor-abertas-seguinte');
    if (!(await seguinte.isEnabled())) return false;
    const anterior = await paginaDasAbertas();
    await clicar(browser.driver, 'gestor-abertas-seguinte');
    await browser.driver.wait(
      async () => {
        const atual = await paginaDasAbertas();
        return atual !== '' && atual !== anterior;
      },
      15000,
      'A página seguinte das licitações abertas não chegou a ser mostrada.',
    );
  }
}

describe('TC-ST-WEB-LIC-005 — Licitações abertas do Gestor de Stock (F015–F018)', () => {
  it('lista a licitação aberta com o artigo e a quantidade e abre o detalhe a partir da lista', async () => {
    // Arrange
    const novo = await artigo();
    const criada = await pedido<Licitacao>('POST', 'licitacoes', gestor, {
      artigoId: novo.id,
      quantidadePretendida: '2.125',
      prazoSubmissao: new Date(Date.now() + 86400000).toISOString(),
    });
    // Act
    const encontrada = await procurarNasAbertas(criada.id);
    // Assert
    expect(encontrada).toBe(true);
    const linha = await texto(browser.driver, `gestor-abertas-linha-${criada.id}`);
    expect(linha).toContain(novo.nome);
    expect(linha).toContain(`${criada.quantidadePretendida} Litro`);
    await clicar(browser.driver, `gestor-abertas-abrir-${criada.id}`);
    await esperarEndereco(browser.driver, `/gestor/licitacoes/${criada.id}`);
    await esperarTexto(browser.driver, 'licitacao-numero', criada.id);
    expect(await texto(browser.driver, 'licitacao-estado')).toContain('Aberto');
  });
  it('não lista uma licitação encerrada', async () => {
    // Arrange
    const criada = await novaLicitacao();
    await pedido('POST', `licitacoes/${criada.id}/encerramento`, gestor, {
      justificacao: 'Encerrada para o teste da lista de abertas',
      propostaSelecionadaId: null,
    });
    // Act
    const encontrada = await procurarNasAbertas(criada.id);
    // Assert
    expect(encontrada).toBe(false);
  });
});
