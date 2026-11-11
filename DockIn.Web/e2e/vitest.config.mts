import { defineConfig } from 'vitest/config';

// Testes de sistema (Selenium): correm em Node, um ficheiro de cada vez, contra a aplicação a correr.
export default defineConfig({
  test: {
    include: ['e2e/**/*.e2e.ts'],
    globalSetup: ['e2e/configuracao/preparacao.mts'],
    environment: 'node',
    reporters: ['default', 'json', 'junit'],
    outputFile: {
      json: 'e2e/resultados/resultados.json',
      junit: 'e2e/resultados/junit.xml',
    },
    fileParallelism: false,
    testTimeout: 60_000,
    hookTimeout: 120_000,
  },
});
