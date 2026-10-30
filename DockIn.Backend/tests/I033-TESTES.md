# I033 — Catálogo de testes de ajustes de inventário

Referência: `m3-plano-testes-backend-v01.md`, v01 de 27/10/2026, secções 4–8. Requisitos funcionais: F014 da DA v05, contratos da API e modelos de classes/dados v02.

Este catálogo aplica o plano aos testes da I033 e à consulta geral de movimentos que a funcionalidade reutiliza. Não renomeia os testes das outras issues.

O pedido HTTP de ajuste identifica a existência por `stockLocalizacaoId`; a API resolve a localização e o lote para o DTO interno do modelo v02. Os testes HTTP verificam a conversão, a rejeição dos antigos campos e a resposta 404 para existência inexistente.

## Convenções aplicadas

- Métodos `MetodoSobTeste_Cenario_ResultadoEsperado`, com blocos Arrange/Act/Assert.
- `Trait("TestCase", "TC-UT|IT-STK|API-n")` por caso documental, `Area` e `Issue=I033` para filtragem. Os sequenciais 3301–3325 reservam o grupo da I033 por nível/área.
- Cada `Theory` identifica um cenário documental; cada linha de dados é uma variação desse cenário. O relatório xUnit/TRX discrimina as entradas.
- Asserções FluentAssertions e Moq/stubs nos testes unitários, sem rede nem base de dados.
- Quantidades com fronteiras decimais extensas são fornecidas como strings e convertidas com cultura invariável, para manter o valor decimal exato.
- Casos válidos e inválidos separados, sem ciclos nem condicionais nos métodos de teste.

## Níveis e cenários

| Nível | Projeto / bateria | Verificação |
|---|---|---|
| UT | Domain / `AjusteStockTests` | Zero, mínimo positivo, nominal, máximo admissível, limite exclusivo e acima; quatro unidades; precisão; justificação; correspondência artigo/lote; artigo inativo e validade ontem/hoje/amanhã. |
| UT | Application / `AjusteInventarioServiceTests` | Autor e relógio do servidor, gravação única, versão antes da quantidade, contagem igual, permissões, IDs, versão máxima, referências em falta e ausência de criação de stock. |
| UT | Application / consulta geral | Restringe ao operador autenticado e preserva o tipo/justificação de entradas, saídas e ajustes. |
| IT | Infrastructure / `AjustesInventarioTests` | Migrations reais, persistência de saldo/versão/movimento, concorrência, retorno da quantidade ao valor inicial, tracking desatualizado, rollback e isolamento entre operadores. |
| IT | API / `AjustesInventarioHttpTests` | WebApplicationFactory com dependências substituídas para isolar formatos, IDs grandes, cabeçalho Location, permissões e erros transversais, incluindo ocultação de detalhes internos. |
| IT | API / `AjustesInventarioPostgreSqlTests` | HTTP → autenticação/autorização → serviço → domínio → EF → PostgreSQL real; valida estado gravado, GET geral do comprovativo e recusa de pedidos sem efeitos na base de dados. |

Os contentores usam `postgres:18-alpine`, timezone UTC e migrations oficiais. Os dados são preparados de forma controlada e isolados antes de cada teste. O relógio do caso de uso é fixo. A validade do lote é `DateOnly`, por isso a fronteira aplicável é um dia; o ajuste aceita lotes expirados, com validade hoje, futura ou ausente.

## Casos documentais

| TestCase | Método / ligação ao código |
|---|---|
| `TC-IT-API-3301` | [`Registar_DadosValidos_Devolve201LocationEContratoComStrings`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L37) |
| `TC-IT-API-3302` | [`Registar_FormatoInvalido_Devolve400SemExecutar`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L67) |
| `TC-IT-API-3303` | [`Registar_PerfilNaoAutorizado_Devolve403SemExecutar`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L94) |
| `TC-IT-API-3304` | [`Registar_SemSessao_Devolve401`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L114) |
| `TC-IT-API-3305` | [`Registar_ErroDoServico_DevolveProblemaTransversal`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L172) |
| `TC-IT-API-3306` | [`Obter_MovimentoDeOutroOperador_Devolve404`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L196) |
| `TC-IT-API-3307` | [`Obter_PerfilNaoAutorizado_Devolve403SemConsultar`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L130) |
| `TC-IT-API-3308` | [`Obter_SemSessao_Devolve401SemConsultar`](DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs#L149) |
| `TC-IT-API-3309` | `Registar_ExistenciaInexistente_Devolve404SemExecutarAjuste` — `DockIn.Api.IntegrationTests/AjustesInventarioHttpTests.cs` |
| `TC-IT-API-3310` | [`Registar_ContagemValida_GravaPostgreSqlEDevolveComprovativo`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L42) |
| `TC-IT-API-3311` | [`Obter_AjusteDoProprioOperador_DevolveComprovativoDoPost`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L76) |
| `TC-IT-API-3312` | [`Registar_ContagemInvalidaOuDesatualizada_DevolveProblemaSemGravar`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L94) |
| `TC-IT-API-3313` | [`Registar_LocalizacaoSemExistencia_Devolve404SemCriarStock`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L123) |
| `TC-IT-API-3314` | [`Registar_GestorSemPermissao_Devolve403SemGravar`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L146) |
| `TC-IT-API-3315` | [`Registar_SemSessao_Devolve401SemGravar`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L163) |
| `TC-IT-API-3316` | [`Obter_AjusteDeOutroOperador_Devolve404`](DockIn.Api.IntegrationTests/AjustesInventarioPostgreSqlTests.cs#L178) |
| `TC-IT-STK-3301` | [`RegistarAsync_InativosELoteExpirado_GravaStockEMovimento`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L74) |
| `TC-IT-STK-3302` | [`RegistarAsync_ContagemInvalida_PreservaSaldoVersaoEHistorico`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L101) |
| `TC-IT-STK-3303` | [`RegistarAsync_LocalizacaoInexistente_NaoCriaStockNemMovimento`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L120) |
| `TC-IT-STK-3304` | [`RegistarAsync_FalhaAoGravarMovimento_ReverteQuantidadeEVersao`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L137) |
| `TC-IT-STK-3305` | [`RegistarAsync_DuasContagensConcorrentes_GravaApenasUma`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L156) |
| `TC-IT-STK-3306` | [`RegistarAsync_QuantidadeRegressouAoValorInicial_RecusaVersaoAntiga`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L182) |
| `TC-IT-STK-3307` | [`RegistarAsync_EntidadeEmTrackingDesatualizada_DaConflitoAoGuardar`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L201) |
| `TC-IT-STK-3308` | [`ObterMovimentoAsync_OutroOperador_NaoExpoeMovimento`](DockIn.Infrastructure.IntegrationTests/Repositories/AjustesInventarioTests.cs#L220) |
| `TC-UT-STK-3301` | [`Ajustar_QuantidadeValida_DefineSaldoVersaoEComprovativo`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L26) |
| `TC-UT-STK-3302` | [`Ajustar_QuantidadeForaDosLimites_NaoAlteraSaldoNemVersao`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L67) |
| `TC-UT-STK-3303` | [`Ajustar_PrecisaoInvalida_NaoAlteraSaldoNemVersao`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L96) |
| `TC-UT-STK-3304` | [`Ajustar_JustificacaoEmFalta_NaoAlteraSaldoNemVersao`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L117) |
| `TC-UT-STK-3305` | [`Ajustar_LoteDeOutraExistencia_NaoAlteraSaldoNemVersao`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L158) |
| `TC-UT-STK-3306` | [`Ajustar_ArtigoDeOutroLote_NaoAlteraSaldoNemVersao`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L175) |
| `TC-UT-STK-3307` | [`Ajustar_ValidadeOntemHojeOuAmanha_AceitaArtigoInativo`](DockIn.Domain.UnitTests/AjusteStockTests.cs#L136) |
| `TC-UT-STK-3310` | [`RegistarAsync_ContagemValida_GravaQuantidadeVersaoEComprovativo`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L49) |
| `TC-UT-STK-3311` | [`RegistarAsync_VersaoDesatualizada_RecusaAntesDeCompararQuantidade`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L80) |
| `TC-UT-STK-3312` | [`RegistarAsync_ContagemOuJustificacaoInvalida_RecusaSemAlterar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L100) |
| `TC-UT-STK-3313` | [`RegistarAsync_UnidadeDiscretaComFracao_RecusaSemAlterar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L126) |
| `TC-UT-STK-3314` | [`RegistarAsync_InativosELoteExpirado_PermiteCorrigirContagem`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L143) |
| `TC-UT-STK-3315` | [`RegistarAsync_ExistenciaEmFalta_NaoCriaStockNemMovimento`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L158) |
| `TC-UT-STK-3316` | [`RegistarAsync_ArmazemIncompativel_RecusaSemGravar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L175) |
| `TC-UT-STK-3317` | [`RegistarAsync_SemPermissao_NaoConsultaNemGrava`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L190) |
| `TC-UT-STK-3318` | [`RegistarAsync_IdentificadoresOuVersaoInvalidos_NaoConsulta`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L205) |
| `TC-UT-STK-3319` | [`RegistarAsync_VersaoNoLimite_NaoAlteraNemGrava`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L224) |
| `TC-UT-STK-3320` | [`RegistarAsync_PedidoNulo_RecusaSemConsultar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L240) |
| `TC-UT-STK-3321` | [`RegistarAsync_LoteInexistente_RecusaSemGravar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L255) |
| `TC-UT-STK-3322` | [`RegistarAsync_ArtigoInexistente_RecusaSemGravar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L271) |
| `TC-UT-STK-3323` | [`RegistarAsync_LocalizacaoInexistente_RecusaSemGravar`](DockIn.Application.UnitTests/AjusteInventarioServiceTests.cs#L287) |
| `TC-UT-STK-3324` | [`ObterAsync_MovimentoDeOutroOperador_DevolveNaoEncontrado`](DockIn.Application.UnitTests/EntradaStockServiceTestes.cs#L140) |
| `TC-UT-STK-3325` | [`ObterAsync_QualquerTipoDeMovimento_PreservaTipoEJustificacao`](DockIn.Application.UnitTests/EntradaStockServiceTestes.cs#L156) |

## Execução e evidências

Validação local de 27/10/2026, .NET SDK 10.0.402, PostgreSQL 18 em Docker e migrations reais:

| Bateria | Testes aprovados | Cobertura de linhas do grupo | Limiar |
|---|---:|---:|---:|
| Domain | 189 | 90,8% (unitários agregados) | 80% |
| Application | 300 | 90,8% (unitários agregados) | 80% |
| Infrastructure | 63 | 72,8% (integração agregada) | 30% |
| API | 114 | 72,8% (integração agregada) | 30% |
| **Total** | **666** | | |

Sem falhas ou testes ignorados. Compilação sem avisos nem erros. Os dois limiares foram verificados com ReportGenerator 5.5.11. Estes resultados correspondem à solução completa; a seleção `Issue=I033` identifica apenas os cenários deste catálogo.

Na pasta `DockIn.Backend`, com Docker em execução:

```powershell
dotnet build DockIn.Backend.sln
dotnet format DockIn.Backend.sln --verify-no-changes --no-restore
dotnet test DockIn.Backend.sln --no-restore --filter "Issue=I033"
dotnet test DockIn.Backend.sln --no-restore --filter "TestCase=TC-UT-STK-3311"
```

Para recolher cobertura e TRX, executar cada projeto com uma pasta de resultados própria, como na pipeline. Exemplo:

```powershell
dotnet test tests/DockIn.Application.UnitTests/DockIn.Application.UnitTests.csproj --no-restore --collect "XPlat Code Coverage" --settings coverage.runsettings --results-directory TestResults/I033/unit/Application --logger "trx;LogFileName=test-results.trx"
```

A configuração `coverage.runsettings` gera Cobertura e OpenCover. O job `backend:coverage` usa ReportGenerator 5.5.11 para agregar os relatórios por grupo e aplicar os limiares: 80% em Domain/Application e 30% em Infrastructure/Api. O filtro do grupo de integração corresponde às camadas indicadas na secção 8.1 do plano. São publicados relatórios HTML, Cobertura, sumário de texto e resultados JUnit/TRX.

Os relatórios gerados localmente ficam em `TestResults/` e `coverage/`, ignorados pelo Git; a pipeline conserva as suas evidências em artefactos do job, associados ao commit. O catálogo e as definições dos testes ficam versionados. Uma execução local com sucesso não substitui a execução na pipeline nem a revisão por outro elemento exigida pelo plano.
