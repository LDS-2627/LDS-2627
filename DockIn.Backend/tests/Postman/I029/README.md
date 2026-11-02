# I029 — Alertas de stock baixo no Postman

A coleção `DockIn-I029.postman_collection.json` contém 39 pedidos. Não prepara dados nem repõe stock automaticamente. O pedido **37** regista uma saída persistente de `0.001` de `artigoIgualId`; preparar e repor os dados conforme indicado abaixo.

## API e contas

Usar uma base PostgreSQL dedicada a testes com as migrations atuais aplicadas. Configurar localmente `ConnectionStrings:DockIn` e `Jwt:Key`, sem guardar segredos no repositório. Na raiz de `DockIn.Backend`:

```powershell
dotnet tool restore
dotnet ef database update --project src/DockIn.Infrastructure --startup-project src/DockIn.Api
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5000
```

Preparar quatro contas ativas, com emails distintos, palavras-passe conhecidas e os perfis seguintes:

| Perfil | Credenciais na coleção | Plataforma usada |
| --- | --- | --- |
| `GestorStock` | `emailGestor`, `passwordGestor` | Web e Mobile, a mesma conta |
| `Administrador` | `emailAdmin`, `passwordAdmin` | Web |
| `Operador` | `emailOperador`, `passwordOperador` | Mobile |
| `Licitador` | `emailLicitador`, `passwordLicitador` | Web |

Para criar contas em falta, autenticar um Administrador Web em `POST /auth/sessoes`, enviando `email`, `palavraPasse` e `plataforma: "Web"`. Usar o `accessToken` como Bearer em `POST /utilizadores`, com um corpo deste formato, alterando nome, email e perfil para cada conta:

```json
{
  "nome": "Gestor I029",
  "email": "gestor-i029@example.test",
  "palavraPasse": "<palavra-passe local de teste>",
  "perfil": "GestorStock"
}
```

Se faltar um administrador inicial, configurar localmente `BootstrapAdmin:Enabled=true`, `BootstrapAdmin:Email` e `BootstrapAdmin:PalavraPasse` antes de arrancar a API; desativar o bootstrap após a criação. Este mecanismo não redefine a palavra-passe de uma conta existente.

## Nove artigos e estado inicial

Criar nove artigos distintos com nomes que contenham o prefixo `I029-PM-`, por exemplo `I029-PM-Abaixo`, `I029-PM-Igual`, etc. Reservar esse prefixo exclusivamente para estes nove artigos. Não criar um nome que corresponda a `I029-PM-NAO-EXISTE`. Se escolheres outro prefixo, atualizar `pesquisaTeste` na coleção.

Os totais da tabela são **globais**, somados sobre todos os lotes e localizações elegíveis do artigo, em todos os armazéns. Não são saldos por localização.

| Variável do ID | Unidade | Artigo ativo | Mínimo | Total elegível inicial | Preparação |
| --- | --- | --- | --- | --- | --- |
| `artigoAbaixoId` | `Quilograma` | Sim | `2.002` | `2.001` | Distribuir, por exemplo, `1.000` e `1.001` por localizações de dois armazéns ativos, usando lotes próprios de cada armazém. |
| `artigoIgualId` | `Quilograma` | Sim | `2.001` | `2.001` | Todo o saldo elegível deve estar no par `loteIgualId`/`localizacaoId`, exatamente `2.001`. |
| `artigoAcimaId` | `Quilograma` | Sim | `2.001` | `2.002` | Stock elegível acima do mínimo. |
| `artigoSemStockId` | `Unidade` | Sim | `1` | `0` | Sem existências. |
| `artigoMinimoZeroId` | `Unidade` | Sim | `0` | `0` | Sem existências. |
| `artigoInativoId` | `Unidade` | Não | `5` | `1` | Preparar uma unidade elegível e depois desativar o artigo. |
| `artigoInelegivelId` | `Unidade` | Sim | `1` | `0` | Ter stock físico positivo apenas em lotes expirados, localizações inativas ou armazéns inativos. |
| `artigoLitroId` | `Litro` | Sim | `0.124` | `0.123` | Stock elegível com três casas decimais. |
| `artigoCaixaId` | `Caixa` | Sim | `2` | `1` | Uma caixa elegível. |

Stock elegível pertence a uma localização e a um armazém ativos e a um lote sem validade ou com validade igual ou posterior à data UTC atual. A validade anterior à data atual exclui o lote. O artigo também tem de estar ativo para gerar alerta. A comparação é estrita: total igual ao mínimo não gera alerta.

Para exercitar a exclusão de stock no artigo `artigoAbaixoId`, acrescentar também stock positivo inelegível sem alterar o total elegível de `2.001`. Para `artigoInelegivelId`, uma preparação completa pode ter uma unidade num lote expirado numa localização ativa, uma unidade numa localização inativa e uma unidade num armazém inativo, sem qualquer existência elegível.

Preparar o stock expirado através de uma fixture ou cópia de base de testes: a API de entradas valida a validade e recusa uma entrada já expirada. Para stock em locais ou armazéns inativos, pode ser preparado enquanto ativos e só depois desativados. Não mudar a data da máquina para simular validade. Rever as datas antes de cada execução para evitar que um lote de teste elegível expire entretanto.

Para criar artigos, usar `POST /catalogo/artigos` com Gestor Web, por exemplo:

```json
{
  "nome": "I029-PM-Igual",
  "descricao": "Dados de teste I029",
  "unidade": "Quilograma",
  "requerValidade": false,
  "nivelMinimoStock": "2.001"
}
```

Preparar as existências em localizações ativas com `POST /movimentos/entradas`, usando Operador Mobile. Para um lote novo, enviar `localizacaoId`, `quantidade` e `novoLote` com `artigoId`, uma `referencia` única e `validade` adequada (ou `null` se não exigir validade). Para um lote existente, enviar `loteId` em vez de `novoLote`. O lote deve pertencer ao mesmo armazém da localização. Os IDs e quantidades são strings. Guardar os IDs reais dos artigos e do lote; não assumir valores fixos.

## Variáveis e execução

Importar `DockIn-I029.postman_collection.json` no Postman e preencher em **Variables**:

- `baseUrl`, por omissão `http://localhost:5000`, e as oito variáveis de credenciais indicadas acima.
- Os nove IDs da tabela, como strings de inteiros positivos distintos e sem zeros iniciais.
- `localizacaoId`: localização ativa, num armazém ativo, contendo o lote do artigo igual ao mínimo.
- `loteIgualId`: lote não expirado de `artigoIgualId`, com saldo exatamente `2.001` nessa localização.
- `pesquisaTeste`: prefixo reservado dos nomes, por omissão `I029-PM-`.

Manter `tokenInvalido` com o valor inválido fornecido. Os logins preenchem `tokenGestorWeb`, `tokenGestorMobile`, `tokenAdmin`, `tokenOperador` e `tokenLicitador`; o pedido 07 preenche `snapshotInicial`. Não preencher esses valores manualmente nem criar variáveis de ambiente com os mesmos nomes, que podem sobrepor as da coleção. Não exportar segredos para o Git.

Executar os 39 pedidos por ordem, numa única iteração do **Collection Runner**, sem operações de stock concorrentes sobre estes dados. Consultar **Scripts > Post-response** e os resultados de todas as asserções.

| Pedidos | Verificação |
| --- | --- |
| 01–05 | Login 200 nas contas e plataformas indicadas. |
| 06–07 | Artigo igual ao mínimo ativo, unidade e mínimo corretos; saldo real `2.001` no lote/localização; guardar quantidades e versões. |
| 08–17 | Cinco alertas iniciais: Abaixo, SemStock, Inelegivel, Litro e Caixa; igualdade, valor acima do mínimo, mínimo zero e artigo inativo não geram alerta. Gestor Web e Mobile têm acesso. |
| 18–23 | Paginação por ID crescente, total `"5"` antes de paginar, última página parcial, páginas vazias, deslocamento elevado e pesquisa sem resultados. |
| 24–30 | Filtros inválidos devolvem 400 com envelope de erro. |
| 31–35 | Token ausente/inválido dá 401; Administrador, Operador e Licitador dão 403. |
| 36 | Quantidades e versões da localização iguais ao snapshot do pedido 07. |
| 37 | Saída de `0.001` com Operador Mobile: 201 e `quantidadeResultante` equivalente a `2.000`. |
| 38–39 | O artigo antes igual ao mínimo passa a gerar alerta; total da pesquisa passa de `"5"` para `"6"`. |

Uma execução só passa quando os 39 pedidos e todas as asserções terminam com sucesso. Um código HTTP esperado, por si só, não basta. Alguns erros interrompem o Runner; outras asserções podem falhar sem impedir os pedidos seguintes, pelo que é necessário consultar o relatório completo.

## Repor o saldo e repetir

Depois de uma execução completa, o saldo do par `loteIgualId`/`localizacaoId` é `2.000`, abaixo do mínimo `2.001`. A coleção não o repõe. Antes de repetir:

1. Consultar `GET /localizacoes/{{localizacaoId}}/stock` com Gestor Web e confirmar o saldo atual do lote e a ausência de alterações concorrentes.
2. **Só se o saldo estiver em `2.000`**, autenticar o Operador em Mobile e enviar `POST {{baseUrl}}/movimentos/entradas`, com Bearer desse operador e `Content-Type: application/json`:

```json
{
  "localizacaoId": "{{localizacaoId}}",
  "loteId": "{{loteIgualId}}",
  "quantidade": "0.001"
}
```

3. Confirmar 201 e `quantidadeResultante` equivalente a `2.001`, e voltar a consultar o stock. Confirmar também que o total global elegível desse artigo voltou a `2.001`.
4. Confirmar que `GET /alertas/stock-baixo?artigoId={{artigoIgualId}}`, com Gestor, devolve lista vazia e `total: "0"`, e que a pesquisa pelo prefixo volta a ter os cinco alertas iniciais.
5. Rever os restantes oito artigos, contas, IDs e datas de validade. Recomeçar a coleção no pedido 01, numa única iteração; o pedido 07 obtém um novo snapshot com as versões atuais.

Esta entrada de reposição é manual e não faz parte dos 39 pedidos. Conserva o histórico da saída e acrescenta um movimento de entrada; não é necessário apagar movimentos ou repor versões antigas. Em alternativa, restaurar uma cópia inicial da base de testes e confirmar novamente os IDs e validades.

Se a execução tiver sido interrompida, consultar primeiro o saldo: pode ter havido persistência no pedido 37 mesmo com uma falha posterior na resposta ou nas asserções. Se já estiver em `2.001`, não adicionar nada. Se tiver outro valor, investigar os movimentos e repor a fixture inicial antes de repetir; não aplicar cegamente a entrada de `0.001`. Reiniciar a API, limpar variáveis ou reimportar a coleção não repõe a base de dados.

As instruções descrevem a execução contra API e PostgreSQL reais. A validação estática da coleção e deste guia não comprova que os cenários passaram nesse ambiente.
