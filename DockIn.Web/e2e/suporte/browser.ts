import type { WebDriver } from 'selenium-webdriver';
import { afterEach, beforeEach } from 'vitest';
import { abrirBrowser, clicar, elemento, entrar, guardarCaptura } from './apoio';

// Um browser novo por teste. Opcionalmente, abre já uma consulta do Gestor.
export function prepararBrowser(ecra?: 'artigos' | 'existencias' | 'alertas-validade' | 'alertas-stock-baixo') {
  let driver: WebDriver | undefined;

  beforeEach(async () => {
    driver = await abrirBrowser();
    if (ecra) {
      await entrar(driver, 'gestor');
      await clicar(driver, `menu-gestor-${ecra}`);
      await elemento(driver, `${ecra}-estado-pagina`);
    }
  });

  afterEach(async ({ task }) => {
    if (!driver) return;

    try {
      if (task.result?.state === 'fail') {
        await guardarCaptura(driver, task.name);
      }
    } finally {
      // Fecha mesmo quando a captura ou a preparação do ecrã falham.
      await driver.quit();
      driver = undefined;
    }
  });

  return {
    get driver(): WebDriver {
      if (!driver) throw new Error('O browser do teste ainda não foi aberto.');
      return driver;
    },
  };
}
