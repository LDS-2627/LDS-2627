# I038 — Evidência das correções

## D02 — Participações alinhadas com o contrato

Opção aplicada: alinhar a implementação com `m2-documentacao-api-v01.md`, secção 10, F019. Não se alterou a documentação formal nem se presumiu uma nova decisão do grupo.

Referências cruzadas: Backlog v08, `Backlog de Projeto!N41:P41`; requisitos v02, RF-F019-01/02; modelo de classes backend v02, secções 6 e 7 (identidade da sessão e acesso às próprias participações); modelo de dados v02, LICITACAO/PROPOSTA e regras de acesso. A conservação da justificação no domínio/base de dados não implica exposição ao Licitador.

- `GET /minhas-participacoes`: apenas licitações encerradas com propostas da conta autenticada; uma entrada por licitação.
- `GET /minhas-participacoes/{id}`: o ID identifica a licitação; o mesmo filtro de estado e participação aplica-se ao detalhe. Aberta, alheia ou inexistente devolve `404`, sem revelar qual a condição.
- Lista e detalhe devolvem `algumaPropostaMinhaSelecionada`, sem justificações internas, IDs de concorrentes ou propostas alheias.
- Neste checkout a rota da lista já não tinha prefixo `/propostas`; os testes HTTP confirmam a rota documentada.

Validação local em 2026-11-04, .NET SDK 10.0.403/Release:

| Evidência | Casos executados | Resultado |
|---|---:|---|
| `ConsultaPropostasTests` | 7 | Passaram |
| `ParticipacoesLicitacaoTests`, PostgreSQL 18 com migrações reais | 3 | Passaram |
| `ParticipacoesHttpTests`, API/autenticação/repositórios/PostgreSQL reais | 5 | Passaram |

IDs: `TC-UT-LIC-3801/3802`, `TC-IT-LIC-9901`, `TC-IT-LIC-3801/3802/3803`, além dos quatro casos unitários preexistentes I036. Os testes parametrizados produzem vários casos com o mesmo ID de cenário.

Execução a partir de `DockIn.Backend` (acrescentar `--logger trx --results-directory <destino>` para exportar evidência):

```powershell
dotnet test tests/DockIn.Application.UnitTests --configuration Release --filter FullyQualifiedName~ConsultaPropostasTests
dotnet test tests/DockIn.Infrastructure.IntegrationTests --configuration Release --filter FullyQualifiedName~ParticipacoesLicitacaoTests
dotnet test tests/DockIn.Api.IntegrationTests --configuration Release --filter FullyQualifiedName~ParticipacoesHttpTests
```

TRX originais desta execução: pasta local do workspace `tmp/i038-defeitos-20261104/d02/` (`unit`, `postgresql`, `http`). A correção técnica e os resultados permitem a revalidação pelo Revisor; não constituem fecho formal, aprovação, entrega ou execução em CI.

## D03 — Pedidos Postman e testes em falta

Aplicado após o commit D02 `1bfae15`:

- Coleção `tests/Postman/I038/DockIn-I038.postman_collection.json` e instruções de preparação/execução. Preservou-se a capitalização `Postman` já usada pelo repositório. A rota de participações usa o contrato corrigido pelo D02.
- `ConsultaPropostasTests`: `ConsultarParticipacoesAsync` verifica identidade da sessão e paginação, recusa de autorização sem acesso ao repositório e paginação inválida (número/tamanho zero ou negativos, tamanho 101 e offset superior a `int.MaxValue`).
- `HistoricoLicitacoesHttpTests`: HTTP real com Gestor criador e outro Gestor, apenas encerradas, ordem/paginação, sessão ausente e perfil/plataforma sem permissão, parâmetros inválidos.
- `ParticipacoesHttpTests`: sessão ausente, perfil/plataforma sem permissão, conta sem participações, paginação válida/inválida e preservação do total, além dos cenários de confidencialidade e detalhe do D02.

| Evidência local, 2026-11-04 | Casos/pedidos | Resultado |
|---|---:|---|
| `ConsultaPropostasTests` | 15 casos | Passaram |
| `ParticipacoesHttpTests` + `HistoricoLicitacoesHttpTests` | 39 casos | Passaram |
| Newman 6.2.3 / coleção I038 | 32 pedidos, 48 asserções | Passaram, zero falhas |

IDs adicionais: `TC-UT-LIC-3803` a `3805`, `TC-IT-LIC-3804` a `3808`, `TC-IT-LIC-3810` a `3814`. Cada teoria tem um único ID de cenário, com vários casos parametrizados.

Os testes HTTP e o Newman usaram a API, sessões, JWT, autorização, serviços, repositórios e PostgreSQL 18 com migrações reais, sem mocks neste percurso. A execução Newman usou Kestrel numa porta local dinâmica, a fixture `HistoricoLicitacoesApiFactory` e um executor temporário fora do repositório; o contentor PostgreSQL foi eliminado no fim. As palavras-passe são exclusivamente de contas efémeras de teste.

```powershell
dotnet test tests/DockIn.Api.IntegrationTests --configuration Release --filter 'FullyQualifiedName~ParticipacoesHttpTests|FullyQualifiedName~HistoricoLicitacoesHttpTests'
dotnet test tests/DockIn.Application.UnitTests --configuration Release --filter FullyQualifiedName~ConsultaPropostasTests
```

Evidência local no workspace: `tmp/i038-defeitos-20261104/d03/unit/d03-unit.trx`, `d03/http/d03-http-final.trx`, `d03/newman/resultado.json` e `d03-newman-final.log`. O JSON Newman contém pedidos/respostas e tokens efémeros; não deve ser versionado ou usado como ambiente de produção. A primeira execução exploratória dos novos testes foi preservada separadamente; os ficheiros `*-final` identificam a execução corrigida.

Os serviços existentes usam `422` para paginação inválida do histórico e `400` para a das participações; testes e coleção verificam essa distinção, sem alterar produção em D03. O Licitador só pode iniciar sessão Web; o cenário de plataforma sem acesso é exercitado com Gestor Mobile, cujo login é permitido.

## Regressão completa antes do commit D03

`dotnet test DockIn.Backend.sln --no-restore --configuration Release --logger trx` executado com sucesso em 2026-11-04: **864/864 casos passaram**, zero falhas e zero ignorados.

| Projeto | Passaram |
|---|---:|
| Domain.UnitTests | 200 |
| Application.UnitTests | 336 |
| Infrastructure.IntegrationTests | 100 |
| Api.IntegrationTests | 228 |

Os quatro TRX e o log estão em `tmp/i038-defeitos-20261104/regressao/` e `regressao.log` no workspace. O manifesto local `manifesto.json` liga os commits, os ficheiros alterados e os resultados aos respetivos SHA-256; `pedidos-respostas-sem-tokens.json` permite consultar a execução Newman sem os tokens. Estes resultados são locais e não substituem a confirmação da correção pelo Revisor.
