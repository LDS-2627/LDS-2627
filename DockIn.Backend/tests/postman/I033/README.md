# I033 — Ajustes de inventário

O Operador, numa sessão Mobile, regista a quantidade contada de uma existência já registada. O ajuste aceita artigo, armazém e localização inativos e lotes expirados. Não cria lotes nem existências.

## Contrato HTTP

### POST `/movimentos/ajustes`

```json
{
  "stockLocalizacaoId": "77",
  "quantidade": "8.125",
  "justificacao": "Contagem física",
  "versaoObservada": "3"
}
```

O contrato HTTP identifica a existência por `stockLocalizacaoId`. A API resolve a localização e o lote dessa existência e constrói o `RegistarAjusteDto` interno definido no modelo de classes v02; `localizacaoId` e `loteId` não são aceites no pedido HTTP.

IDs, quantidade e versão são strings. A quantidade é a nova contagem absoluta, não a diferença a somar ou retirar. A versão observada é a versão da existência usada na contagem, obtida pela consulta de inventário (F011). O pedido não recebe autor nem data: ambos vêm do servidor.

A versão é obrigatória, inteira, não negativa e dentro de `Int64`. Quantidades devem estar no intervalo `[0, 10^15)`, respeitando a unidade: Unidade/Caixa sem frações e Quilograma/Litro até três casas decimais. A justificação é obrigatória e é guardada sem espaços exteriores.

O serviço compara a versão observada com a versão lida antes de avaliar se a quantidade mudou. Uma versão diferente é conflito, incluindo quando a quantidade mudou e voltou ao valor inicial. Com versão atual, uma contagem igual é recusada na Application, conforme a F014 da DA v05, sem movimento nem incremento de versão. A precisão e a justificação continuam a ser validadas pelo domínio.

Sucesso: `201 Created`, cabeçalho `Location: /movimentos/{id}` e o comprovativo:

```json
{
  "id": "123",
  "stockLocalizacaoId": "77",
  "utilizadorId": "3",
  "tipo": "Ajuste",
  "quantidadeResultante": "8.125",
  "justificacao": "Contagem física",
  "data": "2026-10-26T12:00:00.0000000Z"
}
```

É guardada apenas a quantidade resultante. Não são acrescentadas colunas para a quantidade anterior nem para a versão observada.

### GET `/movimentos/{id}`

O endpoint geral existente devolve o comprovativo de qualquer movimento (Entrada, Saida ou Ajuste) do Operador autenticado, incluindo a justificação quando aplicável. Movimentos de outros operadores e identificadores inexistentes devolvem `404`, sem revelar a sua existência. A I033 não acrescenta um GET específico de ajustes.

| Resposta | Situação |
|---|---|
| 400 | Formato incorreto de IDs, quantidade ou versão; campo de formato obrigatório ausente. |
| 401 | Sessão ausente ou inválida. |
| 403 | Perfil ou plataforma sem permissão. |
| 404 | Existência em falta; comprovativo inexistente ou não acessível ao operador. |
| 409 | Versão desatualizada, limite da versão atingido ou incompatibilidade lote/armazém/localização. |
| 422 | Quantidade negativa, igual à atual, fora do limite ou precisão da unidade; justificação ausente ou vazia. |

Erros usam o middleware transversal, com `codigo`, `mensagem` e `traceId`.

## Gravação e concorrência

O caso de uso carrega os dados, compara a versão, chama `StockLocalizacao.Ajustar` e adiciona o movimento. Uma única chamada a `GuardarAsync` grava as alterações através de `SaveChangesAsync`. Todas as consultas novas usam EF Core/LINQ.

O EF usa a sua transação automática para gravar stock e movimento juntos. Uma falha nessa gravação reverte ambos. A propriedade `Versao` mantém `IsConcurrencyToken`: o EF compara novamente a versão original no UPDATE e uma alteração concorrente é convertida em conflito pelo repositório. A Application coordena a operação; o domínio valida e produz o movimento; o EF e o PostgreSQL asseguram a atomicidade e a deteção de conflitos na gravação.

A implementação usa concorrência otimista através de `Versao` e `versaoObservada`, conforme o modelo de classes backend v02, reaproveitando o controlo já existente nas saídas de stock. A proteção contra atualizações perdidas e a gravação atómica são verificadas pelos testes. Depois de uma falha de gravação, uma nova tentativa utiliza um novo contexto, como acontece num novo pedido HTTP.

## Referências e âmbito

F014 da DA v05 homologada e modelos de dados/classes v02. O texto antigo da I033 no backlog ainda menciona quantidade anterior e nova; a DA v05 e o modelo atual determinam a persistência da quantidade resultante. A suite cobre especificamente a precedência do conflito de versão sobre a recusa por quantidade igual.

Esta implementação acrescenta o registo de ajustes e reutiliza a consulta geral de movimentos para os comprovativos. A autorização do ajuste usa IAutorizacao.ExigirOperadorMobile(), alinhada com a I055. As consultas gerais de inventário/F011 e as regras de alteração do catálogo mantêm as suas issues próprias.

## Verificação

Os testes automatizados seguem o plano de testes do backend v01. O [catálogo da I033](../../I033-TESTES.md) liga os cenários aos identificadores `TC-...` e descreve os níveis, os limites e a recolha de cobertura.

Na pasta `DockIn.Backend`:

```powershell
dotnet format DockIn.Backend.sln --verify-no-changes --no-restore
dotnet test DockIn.Backend.sln --no-restore --filter "Issue=I033"
```

Os testes de persistência usam PostgreSQL 18 descartável através de Docker/Testcontainers e aplicam as migrations reais. Incluem aumento, redução, zero, inativos/expirados, operações recusadas, falta de existência, isolamento entre operadores, conflito entre duas contagens, versão desatualizada após retorno à quantidade inicial, tracking desatualizado e rollback por falha no movimento.

## Coleção Postman

Importar `DockIn-I033.postman_collection.json` e preencher `baseUrl`, tokens, stockLocalizacaoId, quantidade contada e versão observada. O stockLocalizacaoId deve identificar uma existência e a quantidade contada deve diferir da atual. Os tokens são exemplos vazios; não incluir credenciais reais no ficheiro.

A coleção usa `baseUrl = http://localhost:5041` por omissão. O pedido `00 — Login Operador Mobile` envia o corpo de autenticação correto e guarda `accessToken` em `tokenOperador`. Preencher `emailOperador` e `passwordOperador` apenas num ambiente local do Postman com as credenciais de um Operador existente, sem as exportar para o Git. O login usa a plataforma `Mobile`. Para os testes 09 e 10, preencher também os tokens de outro perfil e de outro Operador. A inclusão do login não cria utilizadores nem stock.

Executar o login e depois os pedidos numerados. O pedido 01 efetua um ajuste real nos dados de teste e guarda o ID do comprovativo e a versão seguinte em variáveis da coleção. Os pedidos seguintes verificam a consulta, a repetição com versão antiga, a contagem igual com versão atual, validações e permissões. Para repetir a coleção, consultar novamente a existência e atualizar os dados da contagem; não repetir automaticamente um POST cuja resposta se perdeu.
