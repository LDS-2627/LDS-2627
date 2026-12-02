// Testes de sistema da gestão de localizações e ligações pelo Administrador
// (I062, F003, ecrãs W-ADM-03, W-ADM-04 e W-ADM-05). Correm contra a API real.
// Cada teste cria o seu próprio armazém, com nome único, para não mexer no "Armazém E2E"
// do cenário fixo (e2e/dados/cenario.mts). Armazéns e localizações não se apagam
// (inativar não elimina registos), por isso ficam na base de dados.
// O acesso de outros perfis ao ecrã já é testado em TC-ST-WEB-ARM-003 (mesma rota).
import { beforeEach, describe, expect, it } from 'vitest';
import { By, type WebDriver } from 'selenium-webdriver';
import { prepararBrowser } from '../suporte/browser';
import {
  clicar,
  elemento,
  entrar,
  esperarTexto,
  existe,
  linhas,
  pesquisar,
  texto,
} from '../suporte/apoio';

const browser = prepararBrowser();

function nomeUnico(prefixo: string): string {
  return `${prefixo} ${Date.now()}`;
}

async function escrever(driver: WebDriver, testId: string, valor: string): Promise<void> {
  const caixa = await elemento(driver, testId);
  await caixa.clear();
  await caixa.sendKeys(valor);
}

// Escolhe numa caixa de seleção a opção com o texto indicado.
async function escolher(driver: WebDriver, testId: string, opcao: string): Promise<void> {
  const caixa = await elemento(driver, testId);
  await caixa.findElement(By.xpath(`./option[normalize-space()="${opcao}"]`)).click();
}

async function ativo(driver: WebDriver, testId: string): Promise<boolean> {
  return (await elemento(driver, testId)).isEnabled();
}

async function esperarQueFeche(driver: WebDriver, testId: string): Promise<void> {
  await driver.wait(async () => !(await existe(driver, testId)), 15_000, `"${testId}" não fechou.`);
}

// Entra como Administrador, cria um armazém novo e deixa a lista só com ele.
async function prepararArmazem(driver: WebDriver, prefixo: string): Promise<string> {
  const nome = nomeUnico(prefixo);
  await entrar(driver, 'administrador');
  await clicar(driver, 'menu-administrador-armazens');
  await elemento(driver, 'armazens-tabela');
  await clicar(driver, 'armazens-criar');
  await escrever(driver, 'formulario-armazem-nome', nome);
  await clicar(driver, 'formulario-armazem-guardar');
  await esperarTexto(driver, 'armazens-sucesso', `Armazém ${nome} criado.`);
  await pesquisar(driver, 'armazens', nome);
  await esperarTexto(driver, 'armazens-estado-pagina', '(1 registos)');
  return nome;
}

async function criarLocalizacao(driver: WebDriver, codigo: string, tipo: string): Promise<void> {
  await clicar(driver, 'localizacoes-criar');
  await escrever(driver, 'formulario-localizacao-codigo', codigo);
  await escolher(driver, 'formulario-localizacao-tipo', tipo);
  await clicar(driver, 'formulario-localizacao-guardar');
}

describe('TC-ST-WEB-ARM-004 — Criar e editar uma localização', () => {
  beforeEach(async () => {
    await prepararArmazem(browser.driver, 'Armazém Teste Localização');
    await clicar(browser.driver, 'armazem-localizacoes');
  });

  it('a localização criada aparece ativa e a edição altera o tipo', async () => {
    // Act — criar
    await criarLocalizacao(browser.driver, 'REC-01', 'Entrada');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização REC-01 criada.');

    // Assert
    let [linha] = await linhas(browser.driver, 'localizacoes-tabela');
    expect(linha).toContain('REC-01');
    expect(linha).toContain('Entrada');
    expect(linha).toContain('Ativa');

    // Act — editar
    await clicar(browser.driver, 'localizacao-editar');
    await escolher(browser.driver, 'formulario-localizacao-tipo', 'Armazenamento');
    await clicar(browser.driver, 'formulario-localizacao-guardar');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização REC-01 atualizada.');

    // Assert
    [linha] = await linhas(browser.driver, 'localizacoes-tabela');
    expect(linha).toContain('Armazenamento');
  });
});

describe('TC-ST-WEB-ARM-005 — Código de localização repetido no mesmo armazém', () => {
  beforeEach(async () => {
    await prepararArmazem(browser.driver, 'Armazém Teste Código');
    await clicar(browser.driver, 'armazem-localizacoes');
  });

  it('é recusado com mensagem e não cria uma segunda localização', async () => {
    // Arrange
    await criarLocalizacao(browser.driver, 'COR-01', 'Armazenamento');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização COR-01 criada.');

    // Act
    await criarLocalizacao(browser.driver, 'COR-01', 'Saída');

    // Assert
    await esperarTexto(
      browser.driver,
      'formulario-localizacao',
      'O código já existe neste armazém.',
    );
    expect(await linhas(browser.driver, 'localizacoes-tabela')).toHaveLength(1);
  });
});

describe('TC-ST-WEB-ARM-006 — Inativar e reativar uma localização sem a apagar', () => {
  beforeEach(async () => {
    await prepararArmazem(browser.driver, 'Armazém Teste Estado Loc');
    await clicar(browser.driver, 'armazem-localizacoes');
    await criarLocalizacao(browser.driver, 'SAI-01', 'Saída');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização SAI-01 criada.');
  });

  it('a localização inativada continua na lista, identificada, e pode ser reativada', async () => {
    // Act — inativar, com confirmação
    await clicar(browser.driver, 'localizacao-alterar-estado');
    expect(await texto(browser.driver, 'localizacoes-confirmar-estado')).toContain(
      'não são apagados',
    );
    await clicar(browser.driver, 'localizacoes-confirmar');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização SAI-01 inativada.');

    // Assert
    let [linha] = await linhas(browser.driver, 'localizacoes-tabela');
    expect(linha).toContain('SAI-01');
    expect(linha).toContain('Inativa');

    // Act — reativar
    await clicar(browser.driver, 'localizacao-alterar-estado');
    await clicar(browser.driver, 'localizacoes-confirmar');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização SAI-01 reativada.');

    // Assert
    [linha] = await linhas(browser.driver, 'localizacoes-tabela');
    expect(linha).toContain('Ativa');
  });
});

describe('TC-ST-WEB-ARM-007 — Criar e remover ligações entre localizações', () => {
  beforeEach(async () => {
    await prepararArmazem(browser.driver, 'Armazém Teste Ligação');
    await clicar(browser.driver, 'armazem-localizacoes');
    await criarLocalizacao(browser.driver, 'REC-01', 'Entrada');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização REC-01 criada.');
    await criarLocalizacao(browser.driver, 'COR-01', 'Armazenamento');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização COR-01 criada.');
    await clicar(browser.driver, 'localizacoes-fechar');
    await esperarQueFeche(browser.driver, 'localizacoes');
    await clicar(browser.driver, 'armazem-ligacoes');
    await elemento(browser.driver, 'ligacoes-sem-resultados');
  });

  it('cria a ligação, recusa a repetida e a da localização consigo própria, e remove-a', async () => {
    // Act — criar
    await escolher(browser.driver, 'ligacoes-origem', 'REC-01');
    await escolher(browser.driver, 'ligacoes-destino', 'COR-01');
    await clicar(browser.driver, 'ligacoes-guardar');
    await esperarTexto(browser.driver, 'ligacoes-sucesso', 'criada.');

    // Assert
    const [linha] = await linhas(browser.driver, 'ligacoes-tabela');
    expect(linha).toContain('REC-01');
    expect(linha).toContain('COR-01');

    // Act + Assert — a mesma ligação pela ordem inversa é recusada
    await escolher(browser.driver, 'ligacoes-origem', 'COR-01');
    await escolher(browser.driver, 'ligacoes-destino', 'REC-01');
    await clicar(browser.driver, 'ligacoes-guardar');
    await esperarTexto(browser.driver, 'ligacoes-aviso', 'Esta ligação já existe.');
    expect(await linhas(browser.driver, 'ligacoes-tabela')).toHaveLength(1);

    // Act + Assert — origem igual ao destino é recusada
    await escolher(browser.driver, 'ligacoes-destino', 'COR-01');
    await clicar(browser.driver, 'ligacoes-guardar');
    await esperarTexto(browser.driver, 'ligacoes-aviso', 'têm de ser localizações diferentes');

    // Act — remover, com confirmação
    await clicar(browser.driver, 'ligacao-remover');
    await clicar(browser.driver, 'ligacoes-confirmar');
    await esperarTexto(browser.driver, 'ligacoes-sucesso', 'removida.');

    // Assert
    await elemento(browser.driver, 'ligacoes-sem-resultados');
  });
});

describe('TC-ST-WEB-ARM-008 — Armazém inativo bloqueia localizações e ligações', () => {
  beforeEach(async () => {
    await prepararArmazem(browser.driver, 'Armazém Teste Inativo');
    await clicar(browser.driver, 'armazem-localizacoes');
    await criarLocalizacao(browser.driver, 'REC-01', 'Entrada');
    await esperarTexto(browser.driver, 'localizacoes-sucesso', 'Localização REC-01 criada.');
    await clicar(browser.driver, 'localizacoes-fechar');
    await esperarQueFeche(browser.driver, 'localizacoes');
    await clicar(browser.driver, 'armazem-alterar-estado');
    await clicar(browser.driver, 'armazens-confirmar');
    await esperarTexto(browser.driver, 'armazens-sucesso', 'inativado.');
  });

  it('não deixa criar nem alterar localizações', async () => {
    // Act
    await clicar(browser.driver, 'armazem-localizacoes');

    // Assert
    await elemento(browser.driver, 'localizacoes-armazem-inativo');
    await elemento(browser.driver, 'localizacoes-tabela');
    expect(await ativo(browser.driver, 'localizacoes-criar')).toBe(false);
    expect(await ativo(browser.driver, 'localizacao-editar')).toBe(false);
    expect(await ativo(browser.driver, 'localizacao-alterar-estado')).toBe(false);
  });

  it('não deixa criar ligações', async () => {
    // Act
    await clicar(browser.driver, 'armazem-ligacoes');

    // Assert
    await elemento(browser.driver, 'ligacoes-armazem-inativo');
    expect(await ativo(browser.driver, 'ligacoes-origem')).toBe(false);
    expect(await ativo(browser.driver, 'ligacoes-guardar')).toBe(false);
  });
});
