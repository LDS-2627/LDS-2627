import { defineConfig } from 'vitest/config';

// Testes de sistema (Selenium): correm em Node, um ficheiro de cada vez, contra a aplicação a correr.
export default defineConfig({
  test: {
    include: ['e2e/**/*.e2e.ts'],
    globalSetup: ['e2e/preparacao.mts'],
    environment: 'node',
    fileParallelism: false,
    testTimeout: 60_000,
    hookTimeout: 120_000,
  },
});
