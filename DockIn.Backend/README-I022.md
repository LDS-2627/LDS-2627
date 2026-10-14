# DockIn — Localizações e ligações

Implementação de F003 em C# 14 / .NET 10, ASP.NET Core, Entity Framework Core e PostgreSQL.
Abrir `DockIn.Backend.sln` no Visual Studio com suporte a .NET 10 e a carga de trabalho ASP.NET.

## O que está implementado

- Criação, consulta, edição e ativação/inativação de localizações.
- Código não vazio, trim, único no armazém e sensível a maiúsculas; tipo livre não vazio.
- Armazém existente e ativo para todas as alterações de organização.
- ArmazemId fixado na criação e sem campo de edição.
- Ligações sem direção, extremos distintos do mesmo armazém, A < B, sem ID artificial.
- PUT de ligação recusa duplicados com 409, incluindo o par inverso; conforme I022, N9 do Backlog v04. DELETE limitado à ligação, sem eliminar locais, stock ou histórico.
- Consulta paginada de ligações e adjacentes diretos; estado das localizações incluído.
- Autorização por JWT validado: role=Administrador e plataforma=Web, ambas vindas do token assinado.
- Restrições PostgreSQL, transações serializáveis e bloqueio do armazém nas alterações.

## Preparar e executar no Visual Studio

1. Instalar SDK .NET 10 e PostgreSQL. Criar uma base de desenvolvimento `dockin_localizacoes`.
2. Executar `database/001-localizacoes.sql` nessa base, pelo pgAdmin ou psql. O script não migra tabelas já existentes; para integrar no DockIn existente, comparar as restrições e adaptar a migração. Não usar EnsureCreated sobre a base real.
3. Numa base vazia, executar opcionalmente `database/002-dados-demo.sql`. Consultar os IDs criados; não assumir que são sempre 1/2/3.
4. Abrir a solução e definir DockIn.Api como projeto de arranque. Restaurar os pacotes NuGet.
5. Em DockIn.Api, clicar **Gerir Segredos de Utilizador** e configurar:

```json
{
  "ConnectionStrings": {
    "DockIn": "Host=localhost;Port=5432;Database=dockin_localizacoes;Username=postgres;Password=COLOCAR_PASSWORD_LOCAL"
  },
  "Jwt": {
    "Issuer": "DockIn",
    "Audience": "DockIn.Web",
    "SigningKey": "COLOCAR_CHAVE_ALEATORIA_COM_PELO_MENOS_32_BYTES"
  }
}
```

6. Gerar um token exclusivamente para testes locais com `python tools/token-dev.py`; introduzir a mesma chave e copiar o token para `DockIn.Api.http`. Na integração, usar tokens do autenticador real e ajustar a configuração; o módulo não implementa login nem revogação de sessão.
7. Arrancar a API com F5. Aceitar o certificado HTTPS de desenvolvimento quando solicitado.
8. Abrir `src/DockIn.Api/DockIn.Api.http` e executar os pedidos com IDs reais. Alternativamente, usar Postman.

As alterações respondem 400 para dados inválidos, 404 para recursos inexistentes e 409 para conflito. Pedidos não autenticados devolvem 401; perfil/interface não autorizado devolvem 403. Erros de infraestrutura inesperados não são convertidos em sucesso.
IDs JSON são strings; campos desconhecidos são recusados. A paginação usa numeroPagina >= 1 e tamanhoPagina entre 1 e 100, um limite técnico deste módulo.

## Estrutura

Domain: entidades e invariantes. Application: contratos de operações/DTOs. Infrastructure: EF, PostgreSQL, validações de associação e transações. Api: controllers, JSON e autorização. tests/DockIn.Domain.UnitTests: testes xUnit de domínio.

O suporte Armazem mapeia a tabela existente; a sua gestão completa F002 fica no módulo próprio. A consulta `/localizacoes/{id}/adjacentes` é uma extensão administrativa para esta entrega; não substitui a consulta de stock F005 nem concede permissões logísticas ao Administrador. Locais inativos permanecem na topologia física e são identificados como tal; não se calcula capacidade nem disponibilidade de stock.

## Verificar

```powershell
dotnet build DockIn.Backend.sln
dotnet test tests/DockIn.Domain.UnitTests
```

Os testes de domínio verificam texto obrigatório, trim, estado, edição sem alteração de pertença, extremos, canonização e armazéns diferentes. A persistência/HTTP requerem PostgreSQL e token reais.

Verificações de integração a executar: código repetido no mesmo armazém (409), mesmo código em armazéns diferentes (201), A/B e B/A repetidos devolvem 409, sem duplicação, extremos iguais (400), armazéns diferentes (409), armazém inativo (409), recurso inexistente (404), estado omitido (400), acesso sem token (401), perfil errado (403), adjacência em ambos os sentidos e remoção preservando os locais. Executar também duas criações concorrentes com o mesmo código: não podem persistir dois registos.

## Base documental e limites de validação

Entidades e responsabilidades: modelo de classes backend v01, §3. Associação, unicidade, tipos e estado: modelo de dados DockIn, §3.1, dicionário localizacao/ligacao_localizacao e regras F003. Rotas e permissões: contratos API §4.2–4.3 e matriz de permissões F003, no ZIP fornecido na conversa.

A implementação foi integrada no esqueleto do ZIP I040 fornecido, mantendo a solução, os quatro projetos e os quatro projetos de testes. Não foi criada branch, commit ou Merge Request no GitLab. O ambiente de geração não dispõe do SDK dotnet ou de PostgreSQL; compilação, execução dos testes e integração não foram realizadas aqui. Não é declarada aprovação dos quality gates.

## Organização conforme README do monorepositório

Esta pasta corresponde ao backend do ZIP I040 fornecido. Os casos de uso estão na Application/Features/Localizacoes; o contrato de persistência na Application/Abstractions; EF e transações na Infrastructure/Persistence; pedidos HTTP em Api/Contracts/Localizacoes. Abrir a solução pelo Visual Studio. O pacote inclui I022 e testes de domínio, aplicação e HTTP. Os projetos de testes existentes foram preservados; testes PostgreSQL adicionais encontram-se descritos abaixo. Não inclui o login I020, a gestão completa dos armazéns I021, stock I023 ou consultas de existências I024. Na integração de I020/I021, reutilizar as entidades, DbContext e configuração de autenticação comuns; o suporte de armazém e JWT desta entrega permite executar I022 isoladamente.

## Validação e testes da integração I022

Testes adicionados nos projetos Domain.UnitTests, Application.UnitTests e Api.IntegrationTests. A fábrica HTTP usa um esquema de autenticação exclusivo dos testes e persistência em memória substituída para verificar autorização/contratos; esses testes não demonstram validação criptográfica JWT nem persistência PostgreSQL. O Program partial e a fábrica DockInApiFactory originais foram preservados.

```powershell
dotnet restore DockIn.Backend.sln
dotnet build DockIn.Backend.sln --no-restore
dotnet test tests/DockIn.Domain.UnitTests
dotnet test tests/DockIn.Application.UnitTests
dotnet test tests/DockIn.Api.IntegrationTests
```

A API não inicializa/troca a base de dados automaticamente. Executar o SQL numa base de desenvolvimento antes dos pedidos reais. Para validar transações e concorrência, usar PostgreSQL real: repetir código no mesmo armazém, criar par inverso, executar pedidos simultâneos, confirmar inexistência de registos parciais e consultar diretamente localizacao/ligacao_localizacao. O projeto Infrastructure.IntegrationTests original permanece na solução.

### Testes PostgreSQL implementados

O projeto Infrastructure.IntegrationTests inclui quatro testes de persistência: unicidade por armazém, ligações canónicas/adjacência direta, ausência de associações parciais em operações inválidas e duas criações concorrentes do mesmo código. Cada execução cria um esquema `i022_test_<guid>` próprio e elimina apenas esse esquema no fim. Usar uma base e utilizador exclusivos de testes, com permissão de CREATE SCHEMA. Não há EnsureDeleted da base. Sem DOCKIN_TEST_POSTGRES, a execução destes testes falha com indicação de configuração em falta; não é marcada como aprovada nem omitida silenciosamente.

```powershell
$env:DOCKIN_TEST_POSTGRES = "Host=localhost;Database=dockin_testes;Username=USUARIO_TESTE;Password=PASSWORD_TESTE"
dotnet test tests/DockIn.Infrastructure.IntegrationTests
```

Os cenários estão escritos, mas não foram executados neste ambiente. Os logs reais, cobertura, identificação do commit e Merge Request devem ser produzidos pela equipa após execução.
