// Testes de sistema da página inicial do Administrador (I091, F001).
// Critério obrigatório da I091: o teste verifica o conteúdo apresentado, e não apenas que a página abre.
// O protótipo não tem ecrã próprio para esta página; o conteúdo esperado é o do componente
// inicio-administrador e o menu do shell para o perfil Administrador.
import { describe, expect, it } from 'vitest';
import { prepararBrowser } from '../suporte/browser';
import { entrar, esperarEndereco, existe, texto } from '../suporte/apoio';

const browser = prepararBrowser();

describe('TC-ST-WEB-ACC-007 — Conteúdo da página inicial do Administrador', () => {
  it('mostra o título, a mensagem de boas-vindas e as áreas de administração no menu', async () => {
    // Arrange — conta de teste do Administrador

    // Act
    await entrar(browser.driver, 'administrador');

    // Assert
    await esperarEndereco(browser.driver, '/administrador');
    expect(await texto(browser.driver, 'inicio-administrador-titulo')).toBe(
      'Área do Administrador',
    );
    expect(await texto(browser.driver, 'inicio-administrador-boas-vindas')).toBe(
      'Bem-vindo ao painel de administração do DockIn.',
    );
    expect(await texto(browser.driver, 'menu-administrador')).toBe('Início');
    expect(await texto(browser.driver, 'menu-administrador-utilizadores')).toBe('Utilizadores');
    expect(await texto(browser.driver, 'menu-administrador-armazens')).toBe(
      'Armazéns e localizações',
    );
    expect(await texto(browser.driver, 'menu-administrador-artigos')).toBe('Catálogo de artigos');
  });

  it('não mostra as áreas do Gestor de Stock nem do Licitador', async () => {
    // Arrange — conta de teste do Administrador

    // Act
    await entrar(browser.driver, 'administrador');
    await esperarEndereco(browser.driver, '/administrador');

    // Assert
    expect(await existe(browser.driver, 'menu-gestor')).toBe(false);
    expect(await existe(browser.driver, 'menu-licitador')).toBe(false);
  });
});
