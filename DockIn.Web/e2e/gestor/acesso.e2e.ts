// Testes de sistema do acesso aos ecrãs do Gestor de Stock: só o perfil autorizado os abre.
import { describe, expect, it } from 'vitest';
import { prepararBrowser } from '../suporte/browser';
import { entrar, esperarEndereco, existe, navegarSemRecarregar, PerfilTeste } from '../suporte/apoio';

const browser = prepararBrowser();

describe('TC-ST-WEB-ACC-001 — Ecrãs de existências e artigos reservados ao Gestor de Stock', () => {
  it.each<{ perfil: PerfilTeste; rota: string; inicio: string }>([
    { perfil: 'administrador', rota: '/gestor/existencias', inicio: '/administrador' },
    { perfil: 'administrador', rota: '/gestor/artigos', inicio: '/administrador' },
    { perfil: 'licitador', rota: '/gestor/existencias', inicio: '/licitador' },
    { perfil: 'licitador', rota: '/gestor/artigos', inicio: '/licitador' },
  ])(
    'o $perfil é reencaminhado de $rota para a sua página inicial',
    async ({ perfil, rota, inicio }) => {
      // Arrange
      await entrar(browser.driver, perfil);

      // Act
      await navegarSemRecarregar(browser.driver, rota);

      // Assert
      await esperarEndereco(browser.driver, inicio);
      expect(await existe(browser.driver, 'menu-gestor-existencias')).toBe(false);
      expect(await existe(browser.driver, 'menu-gestor-artigos')).toBe(false);
    },
  );
});

describe('TC-ST-WEB-ACC-006 — Ecrãs de alertas reservados ao Gestor de Stock', () => {
  it.each<{ perfil: PerfilTeste; rota: string; inicio: string }>([
    { perfil: 'administrador', rota: '/gestor/alertas-validade', inicio: '/administrador' },
    { perfil: 'administrador', rota: '/gestor/alertas-stock-baixo', inicio: '/administrador' },
    { perfil: 'licitador', rota: '/gestor/alertas-validade', inicio: '/licitador' },
    { perfil: 'licitador', rota: '/gestor/alertas-stock-baixo', inicio: '/licitador' },
  ])(
    'o $perfil é reencaminhado de $rota para a sua página inicial',
    async ({ perfil, rota, inicio }) => {
      // Arrange
      await entrar(browser.driver, perfil);

      // Act
      await navegarSemRecarregar(browser.driver, rota);

      // Assert
      await esperarEndereco(browser.driver, inicio);
      expect(await existe(browser.driver, 'menu-gestor-alertas-validade')).toBe(false);
      expect(await existe(browser.driver, 'menu-gestor-alertas-stock-baixo')).toBe(false);
    },
  );
});
