import js from '@eslint/js';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  // Dependências, resultados gerados e testes ficam fora da análise de produção.
  { ignores: ['node_modules/**', 'dist/**', '.angular/**', 'coverage/**', '**/*.spec.ts'] },
  {
    files: ['src/**/*.ts'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
  },
);
