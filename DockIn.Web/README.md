# DockIn.Web

Frontend web do DockIn (Angular). Usado pelos perfis **Administrador**, **Gestor de Stock** e **Licitador**; o Operador usa apenas a aplicação mobile.

## Requisitos

| Ferramenta | Versão usada |
|---|---|
| Node.js | 24 LTS |
| npm | 11 |
| Angular / Angular CLI | 22.2 |
| TypeScript | 6.0 (modo `strict`) |
| Bootstrap | 5 (só CSS) |
| Testes unitários | Vitest 4 |

A API (`DockIn.Backend`) tem de estar a correr para a aplicação a consumir. Ver o README da raiz do repositório.

## Instalação

```powershell
cd DockIn.Web
npm ci
```

## Execução local

1. Arrancar a API em `http://localhost:5000` (README da raiz):

   ```powershell
   dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5000
   ```

2. Arrancar o frontend:

   ```powershell
   npm start
   ```

3. Abrir `http://localhost:4200`.

Em desenvolvimento, o `ng serve` encaminha os pedidos `/api/*` para `http://localhost:5000` (`proxy.conf.json`). Assim o browser fala sempre com a mesma origem e não é preciso CORS no backend.

## Configuração da URL da API

A URL base da API está em `public/config.json`, lido no arranque da aplicação:

```json
{ "apiBaseUrl": "/api" }
```

- **Sem recompilar:** depois de `npm run build`, editar `dist/dockin-web/browser/config.json` e recarregar a página.
- **Outra porta da API em desenvolvimento:** alterar `target` em `proxy.conf.json`.
- Se `apiBaseUrl` apontar para outra origem (ex.: `https://api.exemplo.pt`), essa API tem de permitir CORS para a origem do frontend.

## Comandos

| Comando | Descrição |
|---|---|
| `npm start` | Servidor de desenvolvimento com proxy para a API |
| `npm run build` | Build de produção em `dist/dockin-web` |
| `npm test` | Testes unitários em modo watch |
| `npm run test:ci` | Testes unitários uma vez (pipeline) |
| `npm run lint` | ESLint no código TypeScript de produção; erros devolvem código de saída diferente de zero |
| `npm run lint:fix` | Aplica as correções automáticas disponíveis do ESLint |
| `npm run format:check` | Verifica a formatação com Prettier |
| `npm run format` | Aplica a formatação com Prettier |

O ESLint 9 usa `eslint.config.mjs`, com os perfis `@eslint/js` recomendado e
`typescript-eslint` recomendado. A análise abrange `src/**/*.ts`; exclui dependências,
resultados gerados e `*.spec.ts`, que são testes. O Prettier verifica também os templates
HTML e os estilos. As terminações de linha existentes são preservadas para permitir a
execução em Windows e Linux.

## Estrutura

```text
src/app/
├── core/          # guards (e interceptors)
│   └── perfil-guard.ts       # só deixa entrar nas rotas do perfil
├── services/
│   ├── config.ts             # lê config.json (apiBaseUrl)
│   ├── api-client.ts         # cliente HTTP único; converte falhas em ErroApi
│   └── auth.ts               # utilizador autenticado (preenchido pelo login, outra issue)
├── models/
│   ├── perfil.ts, utilizador.ts
│   ├── erro-api.ts           # formato único de erro (Problema da API)
│   └── tipos-api.ts          # Id, Quantidade, Instante (string), Pagina<T>, Problema
├── shared/mensagem-erro/     # apresenta um ErroApi
├── layout/shell/             # barra de navegação e menu por perfil
└── features/                 # página inicial de cada perfil (lazy loading)
```

## Convenções para as próximas funcionalidades

- Pedidos à API sempre pelo `ApiClient`, com caminhos relativos (ex.: `this.api.get<Pagina<ArtigoDto>>('/catalogo/artigos')`). Nunca construir a URL completa nem usar `HttpClient` diretamente.
- IDs, versões e quantidades são `string` (`Id`, `Quantidade`). Não converter para `number`: os IDs são de 64 bits.
- Os erros chegam como `ErroApi`; mostrar com `<app-mensagem-erro [erro]="erro()" />`.
- Uma nova área acrescenta a rota em `app.routes.ts` (com `perfilGuard` e `data.perfis`) e a entrada de menu em `layout/shell/shell.ts`, só nos perfis autorizados.
- Esconder opções no frontend não substitui a autorização: o backend valida sempre o perfil e a plataforma.
