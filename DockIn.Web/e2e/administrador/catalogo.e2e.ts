// Testes de sistema do catálogo de artigos do Administrador (I064, F004, ecrãs W-ADM-06/07).
// Correm contra a API real. Os testes que criam artigos usam nomes únicos, para não mexer nos
// artigos do cenário fixo (e2e/dados/cenario.mts). Os artigos não se apagam (desativar não
// elimina registos), por isso ficam na base de dados.
// O "Detergente E2E" tem lotes no cenário: serve para confirmar as recusas da API, que não o alteram.
import { beforeEach, describe, expect, it } from 'vitest';
import { By, type WebDriver } from 'selenium-webdriver';
import { CENARIO } from '../dados/cenario.mts';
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

async function abrirCatalogo(driver: WebDriver): Promise<void> {
  await entrar(driver, 'administrador');
  await clicar(driver, 'menu-administrador-artigos');
  await elemento(driver, 'catalogo-tabela');
}

async function escrever(driver: WebDriver, testId: string, valor: string): Promise<void> {
  const caixa = await elemento(driver, testId);
  await caixa.clear();
  await caixa.sendKeys(valor);
}

async function escolherUnidade(driver: WebDriver, unidade: string): Promise<void> {
  const lista = await elemento(driver, 'formulario-artigo-unidade');
  await lista.findElement(By.css(`option[value="${unidade}"]`)).click();
}

async function guardarAtivo(driver: WebDriver): Promise<boolean> {
  return (await elemento(driver, 'formulario-artigo-guardar')).isEnabled();
}

// O ngModel e o estado do botão só se atualizam depois do clique: espera explícita pela
// ativação, em vez de a ler logo a seguir (plano de testes Web, secção 4.2).
async function esperarGuardarAtivo(driver: WebDriver): Promise<boolean> {
  return driver
    .wait(() => guardarAtivo(driver), 15_000, 'O botão Guardar não chegou a ficar ativo.')
    .then(
      () => true,
      () => false,
    );
}

interface NovoArtigo {
  nome: string;
  unidade: string;
  nivelMinimo: string;
  exigeValidade: boolean;
}

async function preencherArtigo(driver: WebDriver, artigo: NovoArtigo): Promise<void> {
  await escrever(driver, 'formulario-artigo-nome', artigo.nome);
  await escolherUnidade(driver, artigo.unidade);
  await escrever(driver, 'formulario-artigo-nivel-minimo', artigo.nivelMinimo);
  await clicar(
    driver,
    artigo.exigeValidade
      ? 'formulario-artigo-exige-validade'
      : 'formulario-artigo-nao-exige-validade',
  );
}

// Cria um artigo pelo formulário e espera pela confirmação da API.
async function criarArtigo(driver: WebDriver, artigo: NovoArtigo): Promise<void> {
  await clicar(driver, 'catalogo-criar');
  await preencherArtigo(driver, artigo);
  await clicar(driver, 'formulario-artigo-guardar');
  await esperarTexto(driver, 'catalogo-sucesso', `Artigo ${artigo.nome} criado.`);
}

// Filtra a lista pelo nome, para ficar só a linha desse artigo.
async function mostrarSo(driver: WebDriver, nome: string): Promise<string> {
  await pesquisar(driver, 'catalogo', nome);
  await esperarTexto(driver, 'catalogo-estado-pagina', '(1 registos)');
  const [linha] = await linhas(driver, 'catalogo-tabela');
  return linha;
}

describe('TC-ST-WEB-ART-001 — Criar e editar um artigo do catálogo', () => {
  beforeEach(async () => {
    await abrirCatalogo(browser.driver);
  });

  it.each([
    { unidade: 'Caixa', nivelMinimo: '12', exigeValidade: false, validade: 'Não exige' },
    { unidade: 'Quilograma', nivelMinimo: '2.125', exigeValidade: true, validade: 'Exige' },
  ])(
    'o artigo criado em $unidade aparece na lista como ativo',
    async ({ unidade, nivelMinimo, exigeValidade, validade }) => {
      // Arrange
      const nome = nomeUnico(`Artigo Teste ${unidade}`);

      // Act
      await criarArtigo(browser.driver, { nome, unidade, nivelMinimo, exigeValidade });

      // Assert
      const linha = await mostrarSo(browser.driver, nome);
      expect(linha).toContain(unidade);
      expect(linha).toContain(nivelMinimo);
      expect(linha).toContain(validade);
      expect(linha).toContain('Ativo');
    },
  );

  it('a edição altera o nome e o nível mínimo do artigo', async () => {
    // Arrange
    const nome = nomeUnico('Artigo Teste Editar');
    const novoNome = `${nome} B`;
    await criarArtigo(browser.driver, {
      nome,
      unidade: 'Unidade',
      nivelMinimo: '5',
      exigeValidade: false,
    });
    await mostrarSo(browser.driver, nome);

    // Act
    await clicar(browser.driver, 'artigo-editar');
    await escrever(browser.driver, 'formulario-artigo-nome', novoNome);
    await escrever(browser.driver, 'formulario-artigo-nivel-minimo', '8');
    await clicar(browser.driver, 'formulario-artigo-guardar');
    await esperarTexto(browser.driver, 'catalogo-sucesso', `Artigo ${novoNome} atualizado.`);

    // Assert
    const linha = await mostrarSo(browser.driver, novoNome);
    expect(linha).toContain('8');
  });
});

describe('TC-ST-WEB-ART-002 — Exigência de validade escolhida explicitamente', () => {
  beforeEach(async () => {
    await abrirCatalogo(browser.driver);
  });

  it('o formulário de criação abre sem opção escolhida e só deixa guardar depois de escolher', async () => {
    // Arrange
    await clicar(browser.driver, 'catalogo-criar');
    await escrever(browser.driver, 'formulario-artigo-nome', nomeUnico('Artigo Teste Validade'));
    await escolherUnidade(browser.driver, 'Litro');
    await escrever(browser.driver, 'formulario-artigo-nivel-minimo', '1');
    const guardarAntes = await guardarAtivo(browser.driver);

    // Act
    await clicar(browser.driver, 'formulario-artigo-exige-validade');

    // Assert
    expect(guardarAntes).toBe(false);
    expect(await esperarGuardarAtivo(browser.driver)).toBe(true);
  });
});

describe('TC-ST-WEB-ART-003 — Nível mínimo respeita as casas decimais da unidade', () => {
  beforeEach(async () => {
    await abrirCatalogo(browser.driver);
    await clicar(browser.driver, 'catalogo-criar');
  });

  it.each([
    { unidade: 'Unidade', nivelMinimo: '1.5', mensagem: 'não aceita casas decimais' },
    { unidade: 'Caixa', nivelMinimo: '0.1', mensagem: 'não aceita casas decimais' },
    { unidade: 'Quilograma', nivelMinimo: '0.0001', mensagem: 'no máximo 3 casas decimais' },
    { unidade: 'Litro', nivelMinimo: '2.1234', mensagem: 'no máximo 3 casas decimais' },
  ])(
    'em $unidade, o valor $nivelMinimo é recusado sem arredondar',
    async ({ unidade, nivelMinimo, mensagem }) => {
      // Arrange
      await preencherArtigo(browser.driver, {
        nome: nomeUnico('Artigo Teste Precisão'),
        unidade,
        nivelMinimo: '1',
        exigeValidade: false,
      });

      // Act
      await escrever(browser.driver, 'formulario-artigo-nivel-minimo', nivelMinimo);

      // Assert
      expect(await texto(browser.driver, 'formulario-artigo-erro-nivel-minimo')).toContain(
        mensagem,
      );
      expect(await guardarAtivo(browser.driver)).toBe(false);
    },
  );
});

describe('TC-ST-WEB-ART-004 — Recusas da API na alteração de um artigo com lotes', () => {
  const detergente = CENARIO.artigos.detergente;

  beforeEach(async () => {
    await abrirCatalogo(browser.driver);
    await mostrarSo(browser.driver, detergente.nome);
    await clicar(browser.driver, 'artigo-editar');
  });

  it('a alteração da unidade é recusada e a mensagem da API é mostrada', async () => {
    // Arrange
    await escolherUnidade(browser.driver, 'Quilograma');

    // Act
    await clicar(browser.driver, 'formulario-artigo-guardar');

    // Assert
    await esperarTexto(browser.driver, 'mensagem-erro', 'unidade de medida');
    expect(await existe(browser.driver, 'catalogo-sucesso')).toBe(false);
    await clicar(browser.driver, 'formulario-artigo-cancelar');
    expect(await mostrarSo(browser.driver, detergente.nome)).toContain(detergente.unidade);
  });

  it('a alteração da exigência de validade é recusada e a mensagem da API é mostrada', async () => {
    // Arrange
    await clicar(browser.driver, 'formulario-artigo-nao-exige-validade');

    // Act
    await clicar(browser.driver, 'formulario-artigo-guardar');

    // Assert
    await esperarTexto(browser.driver, 'mensagem-erro', 'exigência de validade');
    expect(await existe(browser.driver, 'catalogo-sucesso')).toBe(false);
    await clicar(browser.driver, 'formulario-artigo-cancelar');
    expect(await mostrarSo(browser.driver, detergente.nome)).toContain('Exige');
  });
});

describe('TC-ST-WEB-ART-005 — Desativar e reativar um artigo sem o apagar', () => {
  beforeEach(async () => {
    await abrirCatalogo(browser.driver);
  });

  // Cria um artigo ativo e deixa só a linha dele na lista.
  async function prepararArtigoAtivo(): Promise<string> {
    const nome = nomeUnico('Artigo Teste Estado');
    await criarArtigo(browser.driver, {
      nome,
      unidade: 'Unidade',
      nivelMinimo: '3',
      exigeValidade: false,
    });
    await mostrarSo(browser.driver, nome);
    return nome;
  }

  it('o artigo desativado, depois de confirmado, continua na lista identificado como inativo', async () => {
    // Arrange
    const nome = await prepararArtigoAtivo();

    // Act — desativar, com confirmação
    await clicar(browser.driver, 'artigo-alterar-estado');
    const confirmacao = await texto(browser.driver, 'catalogo-confirmar-estado');
    await clicar(browser.driver, 'catalogo-confirmar');

    // Assert
    expect(confirmacao).toContain('não são apagados');
    await esperarTexto(browser.driver, 'catalogo-sucesso', `Artigo ${nome} desativado.`);
    expect(await mostrarSo(browser.driver, nome)).toContain('Inativo');
  });

  it('o artigo inativo, depois de reativado, volta a ficar identificado como ativo', async () => {
    // Arrange
    const nome = await prepararArtigoAtivo();
    await clicar(browser.driver, 'artigo-alterar-estado');
    await clicar(browser.driver, 'catalogo-confirmar');
    await esperarTexto(browser.driver, 'catalogo-sucesso', `Artigo ${nome} desativado.`);
    await mostrarSo(browser.driver, nome);

    // Act — reativar, com confirmação
    await clicar(browser.driver, 'artigo-alterar-estado');
    await clicar(browser.driver, 'catalogo-confirmar');

    // Assert
    await esperarTexto(browser.driver, 'catalogo-sucesso', `Artigo ${nome} reativado.`);
    expect(await mostrarSo(browser.driver, nome)).toContain('Ativo');
  });
});

describe('TC-ST-WEB-ART-006 — Catálogo de artigos reservado ao Administrador', () => {
  it.each<{ perfil: PerfilTeste; inicio: string }>([
    { perfil: 'gestor', inicio: '/gestor' },
    { perfil: 'licitador', inicio: '/licitador' },
  ])('o $perfil é reencaminhado para a sua página inicial', async ({ perfil, inicio }) => {
    // Arrange
    await entrar(browser.driver, perfil);

    // Act
    await navegarSemRecarregar(browser.driver, '/administrador/artigos');

    // Assert
    await esperarEndereco(browser.driver, inicio);
    expect(await existe(browser.driver, 'menu-administrador-artigos')).toBe(false);
  });
});
