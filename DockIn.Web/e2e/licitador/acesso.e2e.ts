// Testes de sistema do acesso aos ecrãs do Licitador: só o perfil autorizado os abre.
import { describe, expect, it } from 'vitest';
import { prepararBrowser } from '../suporte/browser';
import {
  entrar,
  esperarEndereco,
  existe,
  navegarSemRecarregar,
  PerfilTeste,
} from '../suporte/apoio';

const browser = prepararBrowser();

describe('TC-ST-WEB-ACC-006 — Ecrãs de licitações e propostas reservados ao Licitador', () => {
  it.each<{ perfil: PerfilTeste; rota: string; inicio: string }>([
    { perfil: 'administrador', rota: '/licitador/licitacoes', inicio: '/administrador' },
    { perfil: 'administrador', rota: '/licitador/propostas', inicio: '/administrador' },
    { perfil: 'gestor', rota: '/licitador/licitacoes', inicio: '/gestor' },
    { perfil: 'gestor', rota: '/licitador/propostas', inicio: '/gestor' },
  ])(
    'o $perfil é reencaminhado de $rota para a sua página inicial',
    async ({ perfil, rota, inicio }) => {
      // Arrange
      await entrar(browser.driver, perfil);

      // Act
      await navegarSemRecarregar(browser.driver, rota);

      // Assert
      await esperarEndereco(browser.driver, inicio);
      expect(await existe(browser.driver, 'menu-licitador-licitacoes')).toBe(false);
      expect(await existe(browser.driver, 'menu-licitador-propostas')).toBe(false);
    },
  );
});
