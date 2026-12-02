// Testes de sistema da autenticação na Web com as contas de teste (e2e/configuracao/ambiente.mts).
import { describe, expect, it } from 'vitest';
import { prepararBrowser } from '../suporte/browser';
import { credenciais } from '../configuracao/ambiente.mts';
import {
  clicar,
  entrar,
  esperarEndereco,
  existe,
  PerfilTeste,
  submeterLogin,
  texto,
} from '../suporte/apoio';

const browser = prepararBrowser();

describe('TC-ST-WEB-ACC-002 — Início de sessão por perfil', () => {
  it.each<{ perfil: PerfilTeste; inicio: string }>([
    { perfil: 'administrador', inicio: '/administrador' },
    { perfil: 'gestor', inicio: '/gestor' },
    { perfil: 'licitador', inicio: '/licitador' },
  ])(
    'o $perfil inicia sessão e abre a sua página inicial ($inicio)',
    async ({ perfil, inicio }) => {
      // Arrange — conta de teste do perfil

      // Act
      await entrar(browser.driver, perfil);

      // Assert
      await esperarEndereco(browser.driver, inicio);
    },
  );
});

describe('TC-ST-WEB-ACC-003 — Credenciais inválidas', () => {
  it('uma palavra-passe errada mostra o erro da API e mantém o ecrã de login', async () => {
    // Arrange
    const conta = credenciais('gestor');

    // Act
    await submeterLogin(browser.driver, conta.email, 'palavra-passe-errada');

    // Assert
    expect(await texto(browser.driver, 'mensagem-erro')).not.toBe('');
    expect(await existe(browser.driver, 'shell-terminar-sessao')).toBe(false);
    await esperarEndereco(browser.driver, '/login');
  });
});

describe('TC-ST-WEB-ACC-004 — Operador recusado na Web', () => {
  it('o Operador não inicia sessão na Web e vê o erro da API', async () => {
    // Arrange
    const conta = credenciais('operador');

    // Act
    await submeterLogin(browser.driver, conta.email, conta.palavraPasse);

    // Assert
    expect(await texto(browser.driver, 'mensagem-erro')).not.toBe('');
    expect(await existe(browser.driver, 'shell-terminar-sessao')).toBe(false);
    await esperarEndereco(browser.driver, '/login');
  });
});

describe('TC-ST-WEB-ACC-005 — Fim de sessão', () => {
  it('terminar a sessão volta ao login e indica que a sessão terminou', async () => {
    // Arrange
    await entrar(browser.driver, 'gestor');

    // Act
    await clicar(browser.driver, 'shell-terminar-sessao');

    // Assert
    await esperarEndereco(browser.driver, '/login');
    expect(await texto(browser.driver, 'login-aviso-sessao')).toContain('Sessão terminada');
  });
});
