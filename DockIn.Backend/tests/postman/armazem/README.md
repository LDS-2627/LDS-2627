# Testes Postman — Armazéns

## Preparação

1. Arrancar PostgreSQL de desenvolvimento, com o esquema da aplicação preparado, incluindo a tabela public.armazem.
2. Confirmar a connection string e as credenciais da API. A base temporária criada pelos testes xUnit não prepara a base utilizada pela API.
3. Na pasta DockIn.Backend que contém a implementação de armazéns, executar:

```powershell
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5040
```

4. Manter o terminal aberto.

## Importar e executar

1. No Postman, escolher Import e selecionar armazem.postman_collection.json.
2. Na coleção, abrir Variables e confirmar baseUrl = http://localhost:5040, sem barra final. Não criar variáveis de ambiente com os mesmos nomes: podem sobrepor as variáveis da coleção.
3. Selecionar Run na coleção, todos os pedidos, uma iteração e a ordem numérica apresentada.
4. Confirmar que os 11 pedidos foram executados e que todos os testes ficaram Passed. Os scripts de criação, consulta e alteração param o Runner se a validação falhar; uma execução interrompida não valida os restantes pedidos.
5. Em execução manual, usar Send por ordem e consultar Test Results. Os testes estão em Scripts > Post-response. Se algum pedido falhar, parar e analisar a resposta antes de continuar; a paragem automática aplica-se apenas ao Runner.
6. Enviar uma captura do resumo do Runner. Se houver falhas, enviar também o nome do pedido, estado HTTP, corpo da resposta e mensagem do teste falhado. Não enviar tokens, palavras-passe nem connection strings.

## Cobertura

São 11 pedidos, com um teste por pedido:

| Pedido | Verificação |
| --- | --- |
| 01 | Criação, ID como string, dados, estado ativo e cabeçalho Location. |
| 02 | Consulta e persistência da criação. |
| 03 | Pesquisa sem distinção de maiúsculas, filtro ativo e metadados de paginação. |
| 04 | Atualização do nome; omitir descricao no PUT deve colocá-la a null. |
| 05 | Persistência dos dados atualizados. |
| 06 | Desativação e preservação dos dados. |
| 07 | Consulta por ID de um armazém inativo. |
| 08 | Pesquisa com filtro de inativos. |
| 09 | Reativação e preservação dos dados. |
| 10 | Persistência da reativação. |
| 11 | Após reativar, pesquisa de inativos devolve itens vazios e total "0". |

O pedido 01 gera um nome único e só guarda o ID depois de validar a resposta completa. Cada execução deixa um armazém de teste ativo na base; não existe aqui um pedido de eliminação. Usar uma base de desenvolvimento. Os pedidos seguintes dependem do sucesso da criação.

Os estados esperados são 201 na criação e 200 nas consultas e alterações. Os testes não aceitam 500 como sucesso. Os IDs e os totais são verificados como strings.

## Limitações e diagnóstico

- ECONNREFUSED: confirmar que a API está a executar e que baseUrl corresponde ao endereço do terminal.
- Erro de ligação PostgreSQL: verificar porta, base, utilizador e credenciais.
- public.armazem inexistente: preparar o esquema da base usada pela API. Não basta executar os testes xUnit.
- O contrato exige Administrador:Web. Os pedidos herdam a autenticação da coleção. Quando a autenticação estiver integrada, configurar Authorization > Bearer Token com um token de teste válido. Não exportar tokens reais. Esta coleção não testa 401/403.
- Ficam pendentes os cenários de validação e erro: campos inválidos ou desconhecidos, JSON malformado, paginação inválida, ID inválido ou inexistente e formato contratual das respostas de erro. O tratamento HTTP desses erros foi adiado; esta coleção não confirma que esteja implementado.
- A paginação é verificada apenas para uma pesquisa com um resultado e uma pesquisa vazia; não são testadas várias páginas nem a ordenação de vários armazéns.
- Não verifica referências de outras funcionalidades nem preservação de histórico associado. Esta coleção não certifica integralmente o contrato nem substitui os critérios de aceitação da I021.

## Validação do artefacto

JSON e sintaxe dos scripts JavaScript verificados durante a geração. Os pedidos não foram executados contra a API pelo assistente. O resultado funcional deve ser confirmado no Postman.
