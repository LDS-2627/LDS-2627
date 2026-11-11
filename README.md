# DockIn — Monorepositório

Repositório de implementação do DockIn, organizado por componente. O backend inclui o catálogo de artigos da I023 e segue a arquitetura definida em m2.

## Organização do repositório

| Diretório | Componente | Estado atual |
|---|---|---|
| `DockIn.Backend/` | Backend ASP.NET Core/.NET 10, solução e testes | Catálogo de artigos implementado, com limitações de integração descritas abaixo. |
| `DockIn.Web/` | Frontend Angular | Previsto; diretório e projeto ainda não criados. |
| `DockIn.Mobile/` | Aplicação Android/Kotlin | Base estrutural e configuração Gradle da I057 criadas; sem implementação funcional. |

O `.gitignore` da raiz abrange os três componentes. Cada componente terá a sua
configuração de ferramentas; o `global.json` pertence ao backend.

A opção por um único repositório deve ficar refletida na secção 10.1 do
Regulamento Interno, cuja v02 ainda identifica repositórios separados. Este
README descreve a organização técnica adotada e não substitui esse registo formal.

Este guia de implementação complementa o README cumulativo de submissão,
conservado em `00-indice-e-submissao` na estrutura documental do projeto.

## Backend: projetos e dependências

| Projeto | Responsabilidade | Referências diretas |
|---|---|---|
| DockIn.Domain | Entidades e regras de negócio | Nenhuma |
| DockIn.Application | Casos de uso e contratos de persistência | Domain |
| DockIn.Infrastructure | Persistência e serviços técnicos | Application, Domain |
| DockIn.Api | Entrada HTTP e configuração da aplicação | Application, Infrastructure |

Os projetos encontram-se em `DockIn.Backend/src/` e pertencem à solução
`DockIn.Backend/DockIn.Backend.sln`. A pasta `tests/` fica ao lado de `src/`
e contém os projetos xUnit preparados para as Issues de implementação.

```text
DockIn.Backend/
├── DockIn.Backend.sln
├── global.json
├── src/
│   ├── DockIn.Api/
│   ├── DockIn.Application/
│   ├── DockIn.Domain/
│   └── DockIn.Infrastructure/
└── tests/
    ├── DockIn.Domain.UnitTests/
    ├── DockIn.Application.UnitTests/
    ├── DockIn.Infrastructure.IntegrationTests/
    └── DockIn.Api.IntegrationTests/
```

A Api referencia Infrastructure para configurar as implementações através de
injeção de dependências. Application utiliza os contratos que Infrastructure
implementa. Domain permanece independente dos restantes projetos.

## Backend: convenção de organização interna

A documentação de arquitetura m2, secção 6, define as fronteiras e dependências
dos quatro projetos e declara que não impõe uma estrutura de pastas ou classes
além dessas fronteiras. A organização abaixo é uma convenção de implementação
para orientar as Issues; não corresponde a uma estrutura já prescrita em m2.

Criar subpastas quando existirem ficheiros para colocar nelas. O Executor de
cada Issue organiza os ficheiros que implementa segundo esta convenção e os
modelos de classes aplicáveis; o Revisor verifica a localização e as dependências.

| Projeto | Subpastas, quando necessárias | Conteúdo |
|---|---|---|
| DockIn.Domain | `Entities/`, `Enums/`, `ValueObjects/`, `Exceptions/` | Entidades, estados, objetos de valor e exceções de negócio. |
| DockIn.Application | `Abstractions/`, `Features/<Area>/` | Interfaces de persistência/serviços técnicos e casos de uso agrupados por área funcional, com os respetivos pedidos e resultados. |
| DockIn.Infrastructure | `Persistence/`, `Services/` | Acesso a dados, configurações e implementações dos contratos técnicos definidos na Application. |
| DockIn.Api | `Contracts/<Area>/`, `Middleware/`, `Controllers/` ou `Endpoints/` | Pedidos/respostas HTTP, middleware e operações expostas. Escolher a abordagem HTTP na implementação e mantê-la consistente. |
| Projetos de testes | Subpastas por área funcional | Testes agrupados pelas regras e casos de uso que verificam. |

Dentro das pastas que crescerem, agrupar por área funcional, como `Stock`,
`Transferencias` ou `Licitacoes`, mantendo os nomes das classes definidos nos
modelos técnicos. Os namespaces acompanham o projeto e a organização das pastas.

### Localização dos objetos e serviços

- Entidades de negócio pertencem a Domain. Evitar uma pasta genérica `Models/`
  para misturar entidades, contratos HTTP e objetos de persistência.
- Enums de negócio pertencem a Domain; enums específicos de transporte ou de
  infraestrutura ficam na camada a que pertencem.
- Pedidos e resultados de casos de uso pertencem à respetiva área em Application.
  Se houver vários DTOs nessa área, podem ser agrupados numa subpasta `Dtos/`.
- DTOs de pedidos e respostas HTTP pertencem a `Api/Contracts/<Area>/`. Não expor
  diretamente entidades do domínio ou detalhes de persistência no contrato HTTP.
- Interfaces de persistência e serviços técnicos utilizados pelos casos de uso
  pertencem a Application/Abstractions; as implementações pertencem a Infrastructure.
- Serviços que coordenam casos de uso pertencem à respetiva área de Application;
  uma pasta chamada `Services` não altera a responsabilidade ou a camada do serviço.
- Exceções de negócio pertencem a Domain quando fizerem parte do modelo aprovado.
  Tratamento HTTP de exceções pertence a Api; detalhes de erros de persistência
  pertencem a Infrastructure.

A separação em pastas não cria novos projetos nem autoriza referências contrárias
à arquitetura. Não acrescentar abstrações, DTOs, exceções ou serviços sem uma
necessidade concreta da Issue e dos modelos aplicáveis.

## Backend: compilar e executar

Requer um SDK .NET 10 estável. O `DockIn.Backend/global.json` permite utilizar as versões
atualizadas do SDK 10.0, incluindo novas feature bands.

Entrar na pasta do backend antes de executar os comandos, para que a seleção
do SDK respeite o global.json:

```powershell
cd DockIn.Backend
dotnet restore DockIn.Backend.sln
dotnet build DockIn.Backend.sln --no-restore
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://0.0.0.0:5088
```

A API expõe as operações do catálogo descritas abaixo. A raiz `/` não tem
endpoint definido; HTTP 404 nessa rota não indica que o catálogo esteja indisponível.

## Backend: catálogo de artigos — I023

| Método | Rota | Operação |
|---|---|---|
| GET | `/catalogo/artigos` | Listar artigos, com pesquisa, filtro de estado e paginação. |
| GET | `/catalogo/artigos/{id}` | Consultar um artigo pelo identificador. |
| POST | `/catalogo/artigos` | Criar um artigo, inicialmente ativo. |
| PUT | `/catalogo/artigos/{id}` | Atualizar nome, descrição, unidade e nível mínimo de stock, sujeito às limitações abaixo. |
| PUT | `/catalogo/artigos/{id}/estado` | Ativar ou desativar um artigo sem o eliminar. |
| GET | `/catalogo/unidades` | Consultar unidades e respetiva precisão. |

A listagem aceita `numeroPagina` (mínimo 1), `tamanhoPagina` (1 a 100),
`pesquisa` e `ativo`. Os valores por omissão são página 1 e tamanho 30.

Exemplo de corpo JSON para criar um artigo:

```json
{
  "nome": "Parafuso",
  "descricao": "Parafuso de aço",
  "unidade": "Unidade",
  "nivelMinimoStock": "10"
}
```

O nível mínimo é enviado como texto decimal, com ponto como separador quando
necessário (por exemplo, `"1.500"`). As unidades aceites são `Unidade`, `Caixa`,
`Quilograma` e `Litro`, com essa capitalização. Unidade/Caixa admitem valores
inteiros; Quilograma/Litro admitem até três casas decimais. O mínimo deve ser
maior ou igual a zero e inferior a 10^15, sem arredondamento ou conversão de unidades.

Para desativar um artigo, enviar `{"ativo": false}` para
`PUT /catalogo/artigos/{id}/estado`; para reativar, enviar `{"ativo": true}`.
A desativação altera o estado e conserva o registo.

### Limitações e dependências de integração

- **D01 — consulta de referências:** conforme o acordo da equipa comunicado pelo
  executor, a implementação desta consulta fica fora das correções a realizar
  nesta entrega da I023 e será tratada na integração das dependências. As entidades
  `Lote` e `ArtigoLicitacao` e os respetivos mapeamentos ainda não estão presentes
  nesta branch. `ArtigoRepository.TemReferenciasAsync` continua por implementar:
  uma atualização que altere a unidade chama esse método e lança
  `NotImplementedException`. Assim, a alteração de unidade ainda não está
  operacional nesta versão. A regra de impedir alterações quando existem
  referências mantém-se; esta dependência não é apresentada como defeito resolvido.
- **D03 — unidade e mínimo:** o fluxo atual ainda aplica `AlterarUnidade` antes de
  `DefinirMinimo`. Depois de integrada a consulta de referências, esta ordem pode
  rejeitar uma atualização válida ao validar o mínimo antigo na nova unidade.
- **D04 — estado na edição:** o DTO de atualização ainda contém `Ativo`, mas o
  serviço ignora esse campo. Utilizar a rota `/estado` para alterar o estado.
- A tradução das exceções de negócio para respostas HTTP e as condições de
  autorização devem ser verificadas na integração da API; a existência de
  validações no serviço não comprova, por si só, os códigos HTTP esperados.

A coleção de pedidos e as instruções de utilização encontram-se em
[`tests/postman/artigo/`](DockIn.Backend/tests/postman/artigo/README.md).

## Backend: testes

| Projeto | Finalidade | Referência direta |
|---|---|---|
| DockIn.Domain.UnitTests | Regras e invariantes sem I/O | Domain |
| DockIn.Application.UnitTests | Casos de uso com dependências substituídas | Application |
| DockIn.Infrastructure.IntegrationTests | Persistência e transações | Infrastructure |
| DockIn.Api.IntegrationTests | Contratos HTTP e integração da API | Api |

Os quatro projetos usam xUnit, Microsoft.NET.Test.Sdk e coverlet.collector.
Domain concede acesso aos seus tipos e membros internal exclusivamente a
DockIn.Domain.UnitTests através de InternalsVisibleTo. Isto permite testar
construtores ou fábricas internal quando implementados, sem os tornar públicos.
Membros private continuam privados; as regras e invariantes continuam aplicáveis.
O projeto da Api inclui Microsoft.AspNetCore.Mvc.Testing e a classe
DockInApiFactory, que inicia a aplicação no ambiente Testing.
Existem testes do domínio, serviço, repositório e controller do catálogo.
Os testes de persistência de `ArtigoRepository` usam PostgreSQL 18 através de
Testcontainers e requerem Docker disponível. Os testes com dependências
substituídas não comprovam a integração da consulta de referências do D01.

Este README identifica os testes existentes e os comandos para os executar;
não declara uma execução bem-sucedida. Registar resultados, cobertura e commit
testado nas evidências da entrega. Uma execução sem testes descobertos não
demonstra qualidade das funcionalidades.

Na pasta `DockIn.Backend/`:

```powershell
dotnet test DockIn.Backend.sln
dotnet test tests/DockIn.Domain.UnitTests
dotnet test tests/DockIn.Application.UnitTests
dotnet test tests/DockIn.Infrastructure.IntegrationTests
dotnet test tests/DockIn.Api.IntegrationTests
```

A cobertura pode ser recolhida com
`dotnet test DockIn.Backend.sln --collect:"XPlat Code Coverage"`.

## Backend: configuração local

O appsettings.json versionado contém apenas configuração não sensível.
Fornecer segredos e parâmetros específicos do ambiente através de variáveis
de ambiente ou User Secrets quando configurados na Issue correspondente.
A configuração atual regista o contexto em `Program.cs` e em
`DependencyInjection.cs`, utilizando, respetivamente, `ConnectionStrings__DockIn`
e `ConnectionStrings__DefaultConnection`. Até à harmonização destes registos,
configurar ambas para a mesma base PostgreSQL acessível. Não colocar credenciais
reais nos ficheiros versionados. Em Development, a aplicação chama
`EnsureCreatedAsync`; isso não integra automaticamente entidades ausentes do
modelo nem substitui a gestão do esquema completo.

O .gitignore exclui resultados de compilação, caches de editores, relatórios
gerados, ficheiros .env, configuração local, certificados privados e dados
locais de PostgreSQL. Ficheiros .env.example podem ser versionados desde
que contenham apenas valores fictícios.

## Mobile: estrutura base Android — I057

O projeto `DockIn.Mobile` contém o módulo Android `:app`, configurado com Kotlin
DSL e Jetpack Compose. O namespace e o `applicationId` são `pt.ipp.estg.dockin`.
A `MainActivity` inicia o `HomeScreen` em Compose, com navegação demonstrativa
para Operador e Gestor de Stock. O cliente HTTP comum usa Retrofit, aceita um
token opcional, lê as mensagens e códigos de erro da API e apresenta uma
indicação quando falta ligação. A autenticação real e a associação do perfil à
sessão pertencem à I058; a seleção atual demonstra a navegação da I057.

```text
DockIn.Mobile/
├── .gitattributes
├── app/
│   ├── build.gradle.kts
│   └── src/main/
│       ├── AndroidManifest.xml
│       ├── java/pt/ipp/estg/dockin/
│       │   ├── MainActivity.kt
│       │   ├── app/di/
│       │   ├── core/
│       │   │   ├── config/
│       │   │   ├── network/ApiClient.kt, DockInApi.kt
│       │   │   ├── connectivity/
│       │   │   └── session/
│       │   ├── domain/
│       │   │   ├── model/
│       │   │   └── repository/
│       │   ├── data/
│       │   │   ├── remote/
│       │   │   │   ├── api/
│       │   │   │   ├── dto/
│       │   │   │   └── mapper/
│       │   │   └── repository/
│       │   └── ui/
│       │       ├── navigation/HomeScreen.kt
│       │       ├── components/
│       │       ├── theme/
│       │       └── features/
│       │           ├── operador/
│       │           └── gestorstock/
│       └── res/
│           ├── drawable/
│           ├── mipmap/
│           └── values/
├── gradle/
│   ├── libs.versions.toml
│   └── wrapper/
│       ├── gradle-wrapper.jar
│       └── gradle-wrapper.properties
├── build.gradle.kts
├── settings.gradle.kts
├── gradle.properties
├── gradlew
└── gradlew.bat
```

As pastas ainda vazias contêm `.gitkeep` para serem conservadas no Git. As
funcionalidades específicas serão acrescentadas nas respetivas Issues.

### Versões e dependências

A seleção respeita a indicação de Kotlin 2.0 do Regulamento Interno v04,
aprovado em 04/11/2026, secção 11.2. As versões dos plugins, bibliotecas e
parâmetros de compatibilidade estão centralizadas em
[`gradle/libs.versions.toml`](DockIn.Mobile/gradle/libs.versions.toml).

| Configuração | Versão ou valor |
|---|---|
| Kotlin e plugin do compilador Compose | 2.0.21 |
| Android Gradle Plugin | 8.5.2 |
| Gradle Wrapper | 8.7 |
| Compatibilidade Java/Kotlin JVM | 17 |
| compileSdk / minSdk / targetSdk | 34 / 24 / 34 |
| AndroidX Core KTX | 1.13.1 |
| Activity Compose | 1.9.3 |
| Compose BOM | 2024.09.03 |
| Retrofit e converter Gson | 2.11.0 |

As dependências diretas incluem Core KTX, Activity Compose, Compose UI,
Material 3, Retrofit e converter Gson. As versões Compose são coordenadas pelo
BOM. O Wrapper foi gerado pela tarefa oficial do Gradle, inclui o JAR real e
verifica o SHA-256 da distribuição. O `gradlew` tem modo executável `100755` e
finais de linha LF.

### Preparação local e validação

Selecionar um JDK 17 através de `JAVA_HOME` ou da configuração de Gradle JDK do
Android Studio. Instalar Android SDK Platform 34 e SDK Build Tools 34.0.0 através
do SDK Manager. Indicar a localização do SDK através de `ANDROID_HOME` ou do
`local.properties` gerado pelo Android Studio. Este ficheiro é configuração
local e está excluído do Git, tal como as caches e os resultados de compilação.
Não versionar caminhos absolutos da máquina nem credenciais.

Na raiz do repositório, em PowerShell:

```powershell
cd DockIn.Mobile
.\gradlew.bat --version
.\gradlew.bat projects :app:tasks --all --no-daemon --console=plain
.\gradlew.bat :app:dependencies --configuration debugRuntimeClasspath --no-daemon --console=plain
.\gradlew.bat :app:checkDebugAarMetadata '-Pandroid.builder.sdkDownload=false' --offline --no-daemon --console=plain
.\gradlew.bat :app:assembleDebug --no-daemon --console=plain
```

Por omissão, a app usa `http://10.0.2.2:5088/`, alinhado com a porta do
backend. Para alterar a URL sem editar o código, definir `dockinApiUrl` no
`gradle.properties` pessoal do utilizador ou passar
`-PdockinApiUrl=http://ENDERECO:PORTA/` ao Gradle. O endereço
`10.0.2.2` aponta do emulador Android para o computador anfitrião. Num
dispositivo físico, usar o endereço de rede do computador e garantir que a API
está acessível nessa rede. Em Android Studio, abrir `DockIn.Mobile`, escolher um
emulador ou dispositivo e executar o módulo `app`. Para testar erros da API,
selecionar um perfil e tocar em «Verificar comunicação com a API»; o pedido a
`/auth/me` sem sessão devolve uma resposta de erro. Para testar a falta de
ligação, desligar a rede do emulador/dispositivo e repetir o pedido. A aplicação
deve continuar aberta e apresentar a mensagem.

Em Linux/macOS, usar `./gradlew` em vez de `.\gradlew.bat`. A última verificação
desativa a instalação automática de componentes do SDK e usa as dependências
já presentes na cache.

Na validação inicial da base I057, realizada em 09/11/2026:

- O Wrapper executou Gradle 8.7 com um JDK 17.0.21 temporário; o ambiente tinha
  apenas JDK 25 antes dessa preparação.
- `projects :app:tasks --all` terminou com sucesso, reconhecendo `DockIn.Mobile`
  e o módulo `:app`, incluindo as tarefas Android/Kotlin.
- `:app:dependencies --configuration debugRuntimeClasspath` terminou com sucesso,
  sem dependências por resolver. Uma tarefa temporária de validação, fora dos
  ficheiros versionados, confirmou também a resolução de 55 artefactos de runtime.
- `:app:checkDebugAarMetadata` ficou bloqueado por não encontrar `android-34`.
  O SDK local tinha Platform 37 e Build Tools 36.0.0. Foi também emitido um aviso
  sobre versões diferentes do XML do SDK (v4/v3). Não foram instalados componentes
  Android durante esta verificação.
- O acesso aos repositórios e à distribuição oficial funcionou fora da sandbox;
  a primeira geração do Wrapper tinha sido bloqueada pelo acesso à rede na sandbox.

Numa validação posterior em 09/11/2026, com Android SDK Platform 34 disponível,
`.\gradlew.bat :app:assembleDebug --no-daemon --console=plain` terminou com
`BUILD SUCCESSFUL`. A tarefa `:app:checkDebugAarMetadata` também passou. Esta
compilação confirma a geração do APK da base estrutural; não demonstra que a
aplicação arranque num emulador ou dispositivo, nem os restantes critérios da I057.

Em 09/11/2026, o backend local foi iniciado na porta 5088 com as chaves do `.env`
existente e com `BootstrapAdmin__Enabled=false` apenas para esta verificação,
porque o PostgreSQL configurado na porta 5433 não estava disponível. O pedido
`GET /auth/me` devolveu HTTP 401 com JSON contendo
`codigo=NAO_AUTENTICADO` e a mensagem
`Sessão ausente, inválida, expirada ou revogada.`. O cliente mobile está preparado
para mostrar esses dois campos. A resposta foi verificada diretamente por HTTP;
não houve execução da app contra o backend num emulador ou dispositivo.

Conforme o backlog `m4-backlog-projeto-v09 (1).xlsx`, a demonstração em emulador
ou dispositivo e as respetivas capturas dos cenários de navegação, erro da API e
falta de ligação ainda precisam de ser registadas. A compilação da implementação
foi validada em 09/11/2026 com `:app:assembleDebug` (`BUILD SUCCESSFUL`), mas a
execução em dispositivo não foi validada neste ambiente. Revisão, auditoria e
aceitação seguem a DoD do grupo.

## Fluxo de trabalho

As branches permanentes são master e development. As branches de trabalho
seguem <tipo>/<numero-issue>-<descricao-curta>, com feature ou bugfix.
A integração passa por Merge Request e pelo fluxo de revisão, auditoria,
autorização e aceitação definido nos regulamentos.

## Backend: tratamento de erros e observabilidade — I041

O backend utiliza `ExcecoesMiddleware` para converter exceções conhecidas em respostas HTTP adequadas, no formato `Problema`, com `codigo`, `mensagem`, `traceId` e, quando aplicável, `erros`. Os principais estados são 400 para pedidos inválidos, 401/403 para autenticação e autorização, 404 para recursos inexistentes, 409 para conflitos, 422 para validações semânticas e 500/503 para falhas internas ou indisponibilidade. As respostas 500/503 apresentam mensagens genéricas.

`LoggingPedidosMiddleware` regista método, caminho, estado HTTP e duração. O `TraceId` permite relacionar os logs com as respostas de erro. A configuração está em `ConfiguracaoErros`: os logs são emitidos em JSON com instante UTC e a saída de consola fica desativada no ambiente `Testing`. Os níveis de logging são configuráveis pela secção `Logging:LogLevel`, com possibilidade de substituição por ambiente. Não devem ser incluídos tokens, palavras-passe ou outros segredos nas mensagens e exceções registadas.

Os testes `LogTests` destinam-se a verificar a proteção da resposta de erro 500 e os registos de observabilidade. Para os executar, dentro de `DockIn.Backend`:

```powershell
dotnet test tests/DockIn.Api.IntegrationTests --filter "FullyQualifiedName~LogTests"
```
