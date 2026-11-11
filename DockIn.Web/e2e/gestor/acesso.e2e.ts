// Testes de sistema do acesso aos ecrãs do Gestor de Stock: só o perfil autorizado os abre.
import { WebDriver } from 'selenium-webdriver';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import {
  abrirBrowser,
  entrar,
  esperarEndereco,
  existe,
  guardarCaptura,
  navegarSemRecarregar,
  PerfilTeste,
} from '../apoio';

let driver: WebDriver;

beforeEach(async () => {
  driver = await abrirBrowser();
});

afterEach(async ({ task }) => {
  if (task.result?.state === 'fail') {
    await guardarCaptura(driver, task.name);
  }
  await driver.quit();
});

describe('TC-ST-WEB-ACC-001 — Ecrãs de existências e artigos reservados ao Gestor de Stock', () => {
  it.each<{ perfil: PerfilTeste; rota: string; inicio: string }>([
    { perfil: 'administrador', rota: '/gestor/existencias', inicio: '/administrador' },
    { perfil: 'administrador', rota: '/gestor/artigos', inicio: '/administrador' },
    { perfil: 'licitador', rota: '/gestor/existencias', inicio: '/licitador' },
    { perfil: 'licitador', rota: '/gestor/artigos', inicio: '/licitador' },
  ])('o $perfil é reencaminhado de $rota para a sua página inicial', async ({ perfil, rota, inicio }) => {
    // Arrange
    await entrar(driver, perfil);

    // Act
    await navegarSemRecarregar(driver, rota);

    // Assert
    await esperarEndereco(driver, inicio);
    expect(await existe(driver, 'menu-gestor-existencias')).toBe(false);
    expect(await existe(driver, 'menu-gestor-artigos')).toBe(false);
  });
});
