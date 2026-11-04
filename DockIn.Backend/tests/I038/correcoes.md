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
