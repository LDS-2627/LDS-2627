# I030 — Pesquisa de artigos e existências

Implementação da F011 da PS/DA v05, com os filtros e resultados do modelo de classes v02. As rotas operacionais foram confirmadas pelo responsável da implementação nesta branch. A pesquisa do catálogo é independente da existência de stock: um artigo sem lotes ou sem existências continua a aparecer na pesquisa de artigos.

## Acesso

| Operação | Gestor Web | Gestor Mobile | Operador Mobile | Administrador Web | Licitador Web |
|---|---|---|---|---|---|
| `GET /inventario/artigos` | Sim | Não | Sim | Não | Não |
| `GET /inventario/existencias` | Sim | Não | Sim | Não | Não |
| Gestão e consulta em `/catalogo/*` | Não | Não | Não | Sim | Não |

A API valida a sessão e a política de acesso antes de executar os endpoints. A Application volta a exigir a autorização para a pesquisa. O Operador não recebe permissão para alocações nem para alterar o catálogo. Não há atribuição de utilizadores a armazéns no modelo; os IDs de armazém e localização são filtros, não autorizações adicionais.

## Pesquisa de artigos

```http
GET /inventario/artigos?pesquisa=Caixa&ativo=true&numeroPagina=1&tamanhoPagina=30
Authorization: Bearer <token>
```

- `pesquisa`: contém no nome, sem distinguir maiúsculas/minúsculas, removendo espaços exteriores; omitido ou só espaços não restringe a lista. Reutiliza a pesquisa existente do catálogo, sem impor correspondência na descrição.
- `ativo`: opcional, `true` ou `false`; omitido inclui ambos os estados.
- Página mínima 1, tamanho entre 1 e 100; valores por omissão 1 e 30.
- Ordenação por nome, com desempate por ID. A pesquisa não cria artigos nem exige stock.

```json
{
  "itens": [{
    "id": "100",
    "nome": "Caixas",
    "descricao": null,
    "unidade": "Unidade",
    "requerValidade": false,
    "nivelMinimoStock": "0",
    "ativo": true
  }],
  "numeroPagina": 1,
  "tamanhoPagina": 30,
  "total": "1"
}
```

## Pesquisa de existências

`GET /inventario/stock` e `GET /inventario/existencias` são aliases da mesma consulta. O contrato reconciliado está na [documentação da API, secção 6.2](../../../docs/m3-documentacao-api-v02.md). A referência antiga a `/inventario/lotes` não representa uma operação autónoma implementada nesta entrega.

```http
GET /inventario/existencias?armazemId=10&localizacaoId=101&artigoId=100&loteId=200&numeroPagina=1&tamanhoPagina=30
Authorization: Bearer <token>
```

- Filtros opcionais por `armazemId`, `localizacaoId`, `artigoId` e `loteId`, combinados por **E**. Cada ID fornecido tem de ser um inteiro positivo de 64 bits, sem sinais nem espaços. Um ID omitido não filtra; um ID vazio é inválido.
- `pesquisa`: contém no nome do artigo **OU** na referência do lote **OU** no código da localização, sem distinguir maiúsculas/minúsculas e com trim. `%` e `_` são caracteres literais. Não é feita remoção de acentos.
- Mesmas regras de paginação. Ordenação por artigo, lote, localização e ID da existência.
- O `total` conta as correspondências antes de paginar. Uma página para além do fim devolve `itens: []`, preservando o total.

```json
{
  "itens": [{
    "stockLocalizacaoId": "1",
    "armazemId": "10",
    "localizacaoId": "101",
    "codigoLocalizacao": "A",
    "localizacaoAtiva": true,
    "artigoId": "100",
    "nomeArtigo": "Caixas",
    "loteId": "200",
    "referenciaLote": "L-1",
    "validade": null,
    "unidade": "Unidade",
    "quantidade": "3",
    "versao": "9007199254740993"
  }],
  "numeroPagina": 1,
  "tamanhoPagina": 30,
  "total": "1"
}
```

São devolvidos os saldos registados, discriminados por lote e localização, sem somar artigos, converter unidades ou criar linhas artificiais para artigos sem stock. Incluem-se registos com quantidade zero, artigos/localizações/armazéns inativos e lotes expirados ou sem validade, para permitir a consulta e a contagem física. A localização inativa é identificada por `localizacaoAtiva`. A disponibilidade elegível para alertas de stock baixo tem regras próprias da F010 e não é calculada por esta consulta.

IDs, versão, total e quantidades são strings no HTTP. A quantidade mantém a precisão da unidade, sem arredondamento; datas de validade usam `YYYY-MM-DD` ou `null`. Não há novas tabelas, migrações, transações de escrita ou alterações no domínio nesta issue. As consultas novas usam apenas EF Core/LINQ, com filtros, contagem, ordenação e paginação executados no PostgreSQL.

## Respostas e erros

| HTTP | Situação |
|---|---|
| 200 | Página com resultados ou página vazia. Filtros para IDs inexistentes ou combinações sem correspondência também devolvem página vazia. |
| 400 | Formato de ID, booleano ou paginação inválido, incluindo deslocação de página que exceda o intervalo suportado. |
| 401 | Sessão ausente, inválida, expirada ou revogada. |
| 403 | Perfil/plataforma sem permissão ou conta inativa, segundo a autenticação transversal. |

As falhas usam o contrato transversal `Problema`, com `codigo`, `mensagem`, `traceId` e `erros`. A ausência de resultados não é erro 404.

## Testes e evidências

O [catálogo de testes da I030](../../I030-TESTES.md) liga os cenários aos IDs documentais. Os testes seguem `m3-plano-testes-backend-v01.md`: xUnit, FluentAssertions, Moq na Application, AAA e casos parametrizados; a integração usa PostgreSQL 18 descartável e migrations oficiais, incluindo HTTP, login e autorização reais.

Na pasta `DockIn.Backend`, com Docker em execução:

```powershell
dotnet build DockIn.Backend.sln --no-restore
dotnet format DockIn.Backend.sln --verify-no-changes --no-restore
dotnet test tests/DockIn.Application.UnitTests --no-restore --filter "Issue=I030"
dotnet test tests/DockIn.Infrastructure.IntegrationTests --no-restore --filter "Issue=I030"
dotnet test tests/DockIn.Api.IntegrationTests --no-restore --filter "Issue=I030"
```

A I030 não acrescenta regras de domínio; não tem testes próprios no projeto Domain. Para recolher cobertura sem o filtro da issue, executar todos os testes com `--collect "XPlat Code Coverage" --settings coverage.runsettings` e diretórios de resultados separados por projeto. A pipeline agrega Domain/Application para o limiar de 80% e Infrastructure/API para o de 30%.

## Coleção Postman

Importar `DockIn-I030.postman_collection.json`. Configurar `baseUrl` e os cinco tokens de teste em Variables. Os tokens estão vazios no ficheiro e não devem ser exportados com valores reais. Configurar os quatro IDs dos filtros para uma existência conhecida e `artigoInexistenteId` para um ID comprovadamente inexistente. Os IDs iniciais correspondem ao seed dos testes automatizados, que só existe nos seus contentores descartáveis.

Executar os 15 pedidos por ordem no Collection Runner. Todos são GET e não alteram stock. A coleção verifica contratos, filtros, paginação, ausência de resultados e permissões; não substitui os testes automatizados de precisão e persistência. Os scripts são validados sintaticamente; a execução da coleção no Postman deve ser registada pelo responsável, com a versão da API e os resultados.

## Publicação da branch

É possível implementar e testar numa branch apenas local. Publicar a branch não equivale a publicar a API. Depois de rever e criar os commits, `git push --set-upstream origin HEAD` cria a branch remota e associa o upstream; a abertura de Merge Request e a revisão/auditoria continuam a ser necessárias. Esta implementação não executa commit ou push.
