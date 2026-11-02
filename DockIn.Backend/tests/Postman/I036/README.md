# I036 — Apresentação e consulta de propostas no Postman

Esta pasta contém a coleção `DockIn-I036.postman_collection.json`, com 44 pedidos ordenados. A execução completa cria três propostas persistentes. A coleção não cria contas nem licitações, não aplica migrations, não encerra licitações e não elimina dados.

## Preparar a API

Usar uma base PostgreSQL dedicada a testes, com as migrations atuais aplicadas, incluindo `CriarPropostas`. Configurar `ConnectionStrings:DockIn` e `Jwt:Key` pelos mecanismos locais de configuração (variáveis de ambiente ou user secrets), sem guardar segredos no repositório. A API não aplica migrations automaticamente.

Na raiz de `DockIn.Backend`, com a ferramenta EF disponível:

```powershell
dotnet tool restore
dotnet ef database update --project src/DockIn.Infrastructure --startup-project src/DockIn.Api
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5000
```

Se usares outro endereço, ajustar `baseUrl` na coleção.

## Preparar contas

São necessárias cinco contas ativas, com emails distintos e palavras-passe conhecidas:

| Conta | Perfil | Variáveis a preencher |
| --- | --- | --- |
| Gestor | `GestorStock` | `emailGestor`, `passwordGestor` |
| Licitador A | `Licitador` | `emailLicitadorA`, `passwordLicitadorA` |
| Licitador B | `Licitador` | `emailLicitadorB`, `passwordLicitadorB` |
| Administrador | `Administrador` | `emailAdmin`, `passwordAdmin` |
| Operador | `Operador` | `emailOperador`, `passwordOperador` |

Os licitadores A e B devem começar sem propostas em **qualquer licitação**, pois `/minhas-propostas` é consultado sem filtro e os testes comparam totais exatos.

Para criar contas, autenticar um administrador existente em `POST /auth/sessoes`, com `email`, `palavraPasse` e `plataforma: "Web"`. Usar o `accessToken` devolvido como Bearer em `POST /utilizadores`, por exemplo:

```json
{
  "nome": "Licitador A I036 execução 01",
  "email": "licitador-a-i036-01@example.test",
  "palavraPasse": "<palavra-passe local de teste>",
  "perfil": "Licitador"
}
```

Repetir com nomes, emails e perfis adequados para as contas em falta. Se não existir administrador, configurar `BootstrapAdmin:Enabled=true`, `BootstrapAdmin:Email` e `BootstrapAdmin:PalavraPasse` antes de arrancar a API. O bootstrap cria o administrador se o email não existir; não altera a palavra-passe de uma conta existente. Depois da criação, desativar o bootstrap na configuração local.

O mesmo gestor é autenticado em Web e Mobile pelos pedidos 01 e 02. Os restantes logins usam Web, exceto o Operador, que usa Mobile. Não preencher tokens ou IDs de utilizadores manualmente: os pedidos 01–06 guardam esses valores.

## Preparar licitações e IDs

É necessário um artigo ativo existente. Com uma sessão de Gestor Web, criar duas licitações distintas através de `POST /licitacoes`, usando o ID real desse artigo e um prazo UTC futuro que cubra toda a execução:

```json
{
  "artigoId": "<ID positivo do artigo ativo>",
  "quantidadePretendida": "1",
  "prazoSubmissao": "<data UTC futura no formato yyyy-MM-ddTHH:mm:ssZ>"
}
```

Cada criação deve devolver 201; guardar o `id` de cada resposta como string. A licitação principal deve estar aberta e sem propostas. Preferencialmente, criá-la com outro Gestor Web para também verificar a consulta de recebidas por um gestor que não é o autor. A segunda licitação deve permanecer sem propostas durante toda a execução.

Importar a coleção no Postman e preencher em **Variables**, além das credenciais:

| Variável | Valor necessário |
| --- | --- |
| `baseUrl` | URL da API, por omissão `http://localhost:5000`, sem barra final. |
| `licitacaoId` | ID da licitação principal aberta, com prazo futuro e sem propostas. |
| `licitacaoVaziaId` | ID da segunda licitação existente e sem propostas. |
| `licitacaoInexistenteId` | ID positivo confirmado como inexistente na base de testes. |
| `propostaInexistenteId` | ID positivo confirmado como inexistente na base de testes. |

Os três IDs de licitação devem ser distintos. Todos os IDs são strings de inteiros positivos, sem espaços ou zeros iniciais. Não assumir que um número elevado está livre: confirmar na base de testes ou através da API com uma sessão autorizada. Para o ID de proposta inexistente, confirmar a ausência global na base; um 404 no detalhe próprio também pode significar que pertence a outro licitador.

Manter `tokenInvalido` com o valor inválido fornecido na coleção. Deixar as restantes variáveis calculadas (`token*`, `gestorId`, `licitadorAId`, `licitadorBId`, `propostaA1`, `propostaA2`, `propostaB1` e respetivos IDs) sob controlo dos scripts. Evitar variáveis de ambiente ou globais com os mesmos nomes, que podem sobrepor os valores da coleção. Não exportar credenciais ou tokens para o Git.

## Executar e verificar

No **Collection Runner**, selecionar os 44 pedidos e executar **uma iteração**, pela ordem 01–44. Não executar em paralelo sobre as mesmas contas ou licitações. Consultar as asserções em **Scripts > Post-response** e os resultados do Runner.

| Pedidos | Resultado esperado |
| --- | --- |
| 01–06 | Login 200, perfis corretos e IDs guardados; A e B são contas diferentes. |
| 07–10 | Listas vazias para ambos os licitadores e ambas as licitações, com `total: "0"`. |
| 11–13 | Três respostas 201: A submete `123.45`/7 dias e `999999999999999.99`/2147483647 dias; B submete `0.01`/1 dia. Todas começam com `selecionada: false`. |
| 14–22 | Detalhe próprio, listas e paginação 200; totais A = 2, B = 1 e recebidas = 3, ordenados por submissão e ID decrescentes. Inclui página vazia e deslocamento superior a `int.MaxValue`. |
| 23–26 | Detalhe de outro licitador e recursos inexistentes devolvem 404. |
| 27–34 | Paginação, ID, precisão, tipo e autoria inválidos devolvem 400; valor zero devolve 422. |
| 35–37 | Token ausente ou inválido devolve 401. |
| 38–42 | Perfil ou plataforma sem autorização devolve 403. |
| 43–44 | As consultas e erros não alteraram os dados: A mantém duas propostas e a licitação principal três. |

Os scripts verificam também o contrato das respostas, incluindo IDs e total como strings, valor monetário com duas casas decimais, datas UTC e autoria atribuída pelo servidor. Em caso de falha, a sequência é interrompida; inspecionar o pedido, a resposta e a asserção antes de repetir. Uma execução só passa se todos os 44 pedidos e as respetivas asserções forem concluídos com sucesso.

## Repetir os cenários

Uma execução concluída deixa duas propostas de A e uma de B na licitação principal. Limpar variáveis, voltar a importar a coleção ou reiniciar a API **não repõe a base de dados**. O pedido 01 limpa apenas os valores calculados no Postman.

Para repetir sem apagar dados:

1. Criar dois novos licitadores ativos, sem propostas, com emails únicos.
2. Criar uma nova licitação principal aberta, vazia e com prazo futuro. A licitação vazia anterior pode ser reutilizada se continuar existente e sem propostas; em alternativa, criar outra.
3. Atualizar as credenciais de A e B e os IDs na coleção, e voltar a confirmar que os IDs escolhidos como inexistentes continuam ausentes. Gestor, Administrador e Operador podem ser reutilizados se mantiverem o perfil e estado ativo.
4. Executar novamente uma única iteração completa a partir do pedido 01.

Em alternativa, restaurar uma cópia da base de testes tirada **antes** da execução, com as contas sem propostas e as licitações vazias, e conferir novamente os IDs e o prazo futuro antes de correr a coleção.

Se a execução for interrompida a partir do pedido 11, podem já existir propostas persistidas, mesmo que um teste da resposta tenha falhado. Consultar `/minhas-propostas` para A e B e `/licitacoes/{id}/propostas` como Gestor Web para diagnosticar o estado; para uma nova execução completa, usar dados novos ou restaurar a cópia inicial. Não repetir os POST 11–13 sobre os mesmos dados, pois podem criar propostas adicionais e invalidar os totais esperados.

Este guia documenta a preparação e a execução contra API e PostgreSQL reais; a leitura ou validação estática da coleção não comprova que os cenários passaram nesse ambiente.
