# I022 — Implementar localizações e ligações

Implementação da gestão das localizações de cada armazém e das ligações entre localizações do DockIn, em C#/.NET 10, com API ASP.NET Core e persistência PostgreSQL.

## Identificação

| Campo | Valor |
|---|---|
| Issue | I022 |
| Milestone / Sprint | m3 / s03 |
| Executor | José Ricardo Guimarães Pinto |
| Revisor | Cláudio Alexandre Alves Coelho |
| Auditor | Gonçalo Oliveira Barbosa |
| Referência | Backlog de Projeto v04, folha «Backlog de Projeto», linha 9 |

## Objetivo e funcionalidades

Representar a organização interna dos armazéns e permitir consultar relações de adjacência válidas.

- Criar, consultar e editar localizações.
- Guardar código, tipo e estado ativo/inativo.
- Associar cada localização a um armazém existente.
- Ativar e inativar localizações sem eliminar referências.
- Criar e remover ligações entre localizações do mesmo armazém.
- Consultar as ligações e os vizinhos diretamente ligados.

A consulta de artigos, lotes, quantidades e unidades das existências pertence à **I024**. A I022 consulta a organização física e a adjacência, sem implementar a consulta de stock.

## Organização do código

| Projeto | Conteúdo da I022 |
|---|---|
| DockIn.Domain | Entidades `Localizacao`, `LigacaoLocalizacao`, suporte de `Armazem`, validações e exceções de negócio. |
| DockIn.Application | Pedidos/resultados dos casos de uso, `ILocalizacoesService`, `ILocalizacoesRepository` e `LocalizacoesService`. |
| DockIn.Infrastructure | `DockInContext`, configurações EF e `LocalizacoesRepository`. |
| DockIn.Api | Contratos HTTP, controllers, autorização e configuração. |

A solução é `DockIn.Backend/DockIn.Backend.sln`. Os ficheiros de código encontram-se em `DockIn.Backend/src/`.

## Regras implementadas

- Código e tipo obrigatórios, sem texto vazio; os espaços nos extremos são removidos.
- Código único por armazém e sensível a maiúsculas/minúsculas.
- Tipo de localização como texto livre, sem lista de tipos inventada.
- Novas localizações são criadas ativas.
- O armazém não pode ser alterado pela edição da localização.
- Criação e alterações de organização exigem armazém existente e ativo.
- Ligações sem direção, entre extremos distintos do mesmo armazém.
- Par armazenado na ordem `A < B`; repetição de A/B ou B/A é recusada com `409`.
- Remover uma ligação não elimina as localizações nem executa operações de stock.
- Transações e restrições da base de dados protegem contra registos parciais e duplicados.
- Consultas preservam os estados explícitos das localizações; a inativação não apaga a topologia física.

## Preparação do ambiente

Requer SDK .NET 10, Visual Studio ou VS Code e PostgreSQL.

1. Extrair o projeto e abrir `DockIn.Backend.sln` no Visual Studio, ou a pasta `DockIn.Backend` no VS Code.
2. Criar uma base de desenvolvimento PostgreSQL.
3. Preparar as tabelas `armazem`, `localizacao` e `ligacao_localizacao`, conforme o modelo de dados. No pacote completo da implementação, usar `database/001-localizacoes.sql` numa base nova; o script não migra automaticamente tabelas existentes.
4. Para dados de demonstração, usar `database/002-dados-demo.sql` apenas numa base vazia. Consultar os IDs efetivamente criados.
5. Configurar a API com User Secrets ou variáveis de ambiente.

**Ficheiros auxiliares:** Não inclui as pastas `tests/`, `database/` ou `tools/`. Os comandos e ficheiros dessas pastas referem-se ao pacote completo da I022 entregue anteriormente. Para executar os testes ou os scripts, conservar essas pastas no checkout de trabalho.

### Configuração local

No Visual Studio, clicar com o botão direito em `DockIn.Api` e selecionar **Gerir Segredos de Utilizador**.

```json
{
  "ConnectionStrings": {
    "DockIn": "Host=localhost;Port=5432;Database=dockin;Username=UTILIZADOR;Password=PASSWORD_LOCAL"
  },
  "Jwt": {
    "Issuer": "DockIn",
    "Audience": "DockIn.Web",
    "SigningKey": "SUBSTITUIR_POR_CHAVE_ALEATORIA_COM_PELO_MENOS_32_BYTES"
  }
}
```

Não colocar passwords ou chaves reais no código versionado. A gestão completa dos armazéns e a autenticação do projeto pertencem às issues próprias; reutilizar a sua configuração na integração.

## Compilar e executar

Na pasta `DockIn.Backend`, com os projetos referenciados pela solução presentes:

```powershell
dotnet restore DockIn.Backend.sln
dotnet build DockIn.Backend.sln
dotnet run --project src/DockIn.Api
```

Também é possível executar o projeto `DockIn.Api` diretamente, quando se pretende testar apenas a API:

```powershell
dotnet run --project src/DockIn.Api
```

Usar o endereço que aparece em `Now listening on`. No Visual Studio, definir `DockIn.Api` como projeto de arranque e executar com F5.

## Autorização

Os endpoints da I022 exigem token JWT válido com:

- Perfil: `Administrador`.
- Plataforma: `Web`.

Enviar o token no cabeçalho `Authorization: Bearer TOKEN`. Sem autenticação, a resposta é `401`; perfil ou plataforma não autorizados recebem `403`.

O script `tools/token-dev.py`, disponibilizado no pacote completo, gera um token exclusivamente para testes locais com a chave configurada. Na integração com a I020, usar os tokens do autenticador real.

## Endpoints

| Método | Rota | Operação |
|---|---|---|
| GET | `/localizacoes` | Listar, com filtros `armazemId` e `ativa` e paginação. |
| POST | `/localizacoes` | Criar localização. |
| GET | `/localizacoes/{id}` | Consultar localização. |
| PUT | `/localizacoes/{id}` | Alterar código e tipo. |
| PUT | `/localizacoes/{id}/estado` | Ativar ou inativar. |
| GET | `/localizacoes/{id}/adjacentes` | Consultar vizinhos diretos da topologia. |
| GET | `/ligacoes` | Listar ligações, com filtro de armazém e paginação. |
| PUT | `/ligacoes/{localizacaoAId}/{localizacaoBId}` | Criar ligação; recusar duplicados. |
| DELETE | `/ligacoes/{localizacaoAId}/{localizacaoBId}` | Remover ligação. |

Paginação: `numeroPagina` a partir de 1 e `tamanhoPagina` entre 1 e 100. IDs no corpo JSON são strings; campos desconhecidos são recusados.

### Criar uma localização

```http
POST /localizacoes
Authorization: Bearer TOKEN
Content-Type: application/json
```

```json
{
  "armazemId": "1",
  "codigo": "A-01",
  "tipo": "Prateleira"
}
```

Resposta esperada: `201 Created`. O armazém indicado tem de existir e estar ativo.

### Alterar dados e estado

Para `PUT /localizacoes/{id}`:

```json
{
  "codigo": "A-02",
  "tipo": "Corredor"
}
```

Para `PUT /localizacoes/{id}/estado`:

```json
{
  "ativa": false
}
```

### Criar e consultar uma ligação

```http
PUT /ligacoes/1/2
Authorization: Bearer TOKEN
```

```http
GET /localizacoes/1/adjacentes
Authorization: Bearer TOKEN
```

Usar os IDs reais das localizações. Uma ligação repetida, incluindo o par inverso, recebe `409`.

## Respostas relevantes

| Código HTTP | Situação |
|---|---|
| 200 | Consulta, edição, alteração de estado ou criação de ligação concluída. |
| 201 | Localização criada. |
| 204 | Remoção de ligação concluída. |
| 400 | Dados, identificadores ou paginação inválidos; extremos iguais. |
| 401 | Autenticação ausente ou inválida. |
| 403 | Perfil ou plataforma não autorizados. |
| 404 | Armazém ou localização não encontrados. |
| 409 | Código/ligação duplicados, armazém inativo, armazéns diferentes ou conflito concorrente. |

## Testes e resultados

Com os projetos de testes presentes, executar na pasta `DockIn.Backend`:

```powershell
dotnet test tests/DockIn.Domain.UnitTests --logger "trx;LogFileName=domain.trx" --results-directory TestResults
dotnet test tests/DockIn.Application.UnitTests --logger "trx;LogFileName=application.trx" --results-directory TestResults
dotnet test tests/DockIn.Api.IntegrationTests --logger "trx;LogFileName=api.trx" --results-directory TestResults
```

Os testes HTTP utilizam autenticação e persistência substituídas no ambiente de testes. Não demonstram, por si, validação de tokens reais nem persistência PostgreSQL.

Para os testes de persistência, quando os cenários da I022 estiverem presentes em `Infrastructure.IntegrationTests`:

```powershell
$env:DOCKIN_TEST_POSTGRES = "Host=localhost;Database=dockin_testes;Username=UTILIZADOR_TESTE;Password=PASSWORD_TESTE"
dotnet test tests/DockIn.Infrastructure.IntegrationTests --logger "trx;LogFileName=postgres.trx" --results-directory TestResults
```

Usar uma base exclusiva de testes. A fixture do pacote completo cria e elimina apenas o seu esquema temporário. Os relatórios `.trx` são guardados em `DockIn.Backend/TestResults` quando os comandos são executados nessa pasta.

### Cenários a comprovar

- Criação, consulta, edição e mudança de estado.
- Código repetido no mesmo armazém recusado; código igual em armazéns diferentes permitido.
- Ligação duplicada ou inversa, extremos iguais e armazéns diferentes recusados.
- Armazém inexistente ou inativo tratado corretamente.
- Consulta de adjacência em ambos os sentidos, limitada aos vizinhos diretos.
- Remoção de ligação sem eliminar localizações.
- Operações inválidas sem registos parciais.
- Permissões, persistência e pedidos concorrentes.

## Evidências da issue

Conservar código e testes versionados, identificação do commit testado, Merge Request associado à I022, resultados reais dos testes, pedidos/respostas da API, verificação dos dados persistidos e documentação atualizada, conforme O9 do Backlog.

A execução inicial dos testes HTTP revelou um erro nos atributos de validação dos records. A correção substitui `[property: Required]` por `[Required]` nos parâmetros dos três records de `Pedidos.cs`, preservando a obrigatoriedade dos campos. O Executor confirmou a resolução na conversa; os resultados finais devem ser comprovados pelos relatórios da execução real.

Este README não declara todos os testes aprovados, cobertura atingida, auditoria concluída ou aceitação formal. 