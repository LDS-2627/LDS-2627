# I030 — Catálogo de testes

Âmbito: pesquisa de artigos e existências. Os identificadores abaixo correspondem aos atributos `Trait("TestCase", ...)` dos testes versionados; os casos parametrizados podem produzir várias execuções.

## Casos automatizados

| Identificador | Cenário (nome do teste) | Ficheiro |
|---|---|---|
| `TC-IT-API-3001` | `Consultar_PerfilEPlataformaAutorizados_DevolvePagina` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3002` | `Consultar_FiltrosDePesquisa_DevolveCorrespondenciasPersistidas` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3003` | `ConsultarExistenciasAsync_ValoresPersistidos_PreservaPrecisaoEstadoEVersao` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3004` | `Consultar_PaginacaoValida_MantemTotalAntesDaPagina` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3005` | `Consultar_FiltrosInvalidos_DevolveProblema400` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3006` | `Consultar_PerfilSemPermissao_Devolve403` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3007` | `Consultar_SemSessao_Devolve401` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3008` | `Consultar_SessaoRevogada_Devolve401` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3009` | `Consultar_TokenInvalido_Devolve401` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3010` | `ListarCatalogo_PerfilDeInventario_NaoObtemPermissoesDeAdministrador` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3011` | `Alocar_OperadorMobile_NaoAdquirePermissaoPelaPesquisa` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3012` | `ListarCatalogo_AdministradorWeb_MantemConsultaDoCatalogo` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-API-3013` | `ListarCatalogo_SemSessao_Devolve401` | [PesquisaInventarioHttpTests.cs](DockIn.Api.IntegrationTests/PesquisaInventarioHttpTests.cs) |
| `TC-IT-STK-3001` | `ConsultarAsync_SemFiltros_DiscriminaLotesLocaisUnidadesEVersoes` | [ConsultaInventarioRepositoryTests.cs](DockIn.Infrastructure.IntegrationTests/Repositories/ConsultaInventarioRepositoryTests.cs) |
| `TC-IT-STK-3002` | `ConsultarAsync_FiltrosIndividuaisOuCombinados_DevolveApenasCorrespondencias` | [ConsultaInventarioRepositoryTests.cs](DockIn.Infrastructure.IntegrationTests/Repositories/ConsultaInventarioRepositoryTests.cs) |
| `TC-IT-STK-3003` | `ConsultarAsync_PesquisaTextual_RespeitaTrimMaiusculasELiterais` | [ConsultaInventarioRepositoryTests.cs](DockIn.Infrastructure.IntegrationTests/Repositories/ConsultaInventarioRepositoryTests.cs) |
| `TC-IT-STK-3004` | `ConsultarAsync_PaginasSucessivas_MantemOrdemETotal` | [ConsultaInventarioRepositoryTests.cs](DockIn.Infrastructure.IntegrationTests/Repositories/ConsultaInventarioRepositoryTests.cs) |
| `TC-IT-STK-3005` | `ListarAsync_PesquisaDeArtigos_IncluiCatalogoSemExistencias` | [ConsultaInventarioRepositoryTests.cs](DockIn.Infrastructure.IntegrationTests/Repositories/ConsultaInventarioRepositoryTests.cs) |
| `TC-UT-STK-3001` | `ConsultarExistenciasAsync_FiltrosValidos_DevolvePaginaDoRepositorio` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3002` | `ConsultarExistenciasAsync_PaginacaoNosLimites_Aceita` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3003` | `ConsultarExistenciasAsync_PaginacaoInvalida_RecusaSemConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3004` | `ConsultarExistenciasAsync_IdentificadorInvalido_RecusaSemConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3005` | `ConsultarExistenciasAsync_SemPermissao_RecusaAntesDeValidarOuConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3006` | `PesquisarArtigosAsync_SemSessao_NaoConsultaCatalogo` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3007` | `PesquisarArtigosAsync_PaginacaoInvalida_RecusaSemConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3008` | `PesquisarArtigosAsync_ArtigoSemExistencias_PreservaDadosDoCatalogo` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3009` | `ConsultarExistenciasAsync_FiltroNulo_RecusaSemConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |
| `TC-UT-STK-3010` | `PesquisarArtigosAsync_FiltroNulo_RecusaSemConsultar` | [ConsultaInventarioServiceTests.cs](DockIn.Application.UnitTests/ConsultaInventarioServiceTests.cs) |

## Execução

A partir de `DockIn.Backend`, com Docker em execução para os testes de integração:

```powershell
dotnet test tests/DockIn.Application.UnitTests --filter "Issue=I030"
dotnet test tests/DockIn.Infrastructure.IntegrationTests --filter "Issue=I030"
dotnet test tests/DockIn.Api.IntegrationTests --filter "Issue=I030"
```

A coleção [Postman da I030](postman/I030/DockIn-I030.postman_collection.json) contém os cenários de consulta, filtros, paginação e controlo de acesso. Configurar as variáveis conforme o [README](postman/I030/README.md). Este catálogo identifica testes existentes; a sua presença não constitui evidência de aprovação nem valida, por si só, as permissões de referência.
