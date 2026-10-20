# Testes Postman — Artigos

## Preparação

1. Arrancar PostgreSQL de desenvolvimento, com o esquema da aplicação preparado.
2. Confirmar a connection string e as credenciais da API. A base temporária criada por EnsureCreatedAsync nos testes xUnit não prepara a base utilizada pela API.
3. Na pasta DockIn.Backend, executar:

```powershell
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5040
```

4. Manter o terminal aberto.

## Importar e executar

1. No Postman, escolher Import e selecionar artigo.postman_collection.json.
2. Na coleção, abrir Variables e confirmar baseUrl = http://localhost:5040, sem barra final. Não criar variáveis de ambiente com os mesmos nomes: podem sobrepor as variáveis da coleção.
3. Selecionar Run na coleção, todos os pedidos, uma iteração e a ordem numérica apresentada.
4. Confirmar que todos os testes ficam Passed. Em execução manual, usar Send por ordem e consultar Test Results. Os testes estão em Scripts > Post-response.
5. Guardar uma captura do resultado da execução e anexar a coleção à issue. Uma execução com testes falhados não valida a API.

## Cobertura

São 14 pedidos: unidades, criação e Location, consulta, pesquisa sem distinção de maiúsculas, paginação, atualização e persistência, desativação, filtros, reativação e JSON malformado. O pedido 14 verifica a rejeição de JSON malformado.

O pedido 02 cria um nome único e guarda o ID para os restantes pedidos. Cada execução deixa um artigo de teste na base; não existe aqui um pedido de eliminação. Usar uma base de desenvolvimento. Os pedidos seguintes dependem do sucesso da criação.

Os estados esperados são 201 na criação, 200 nas consultas/alterações e 400 no JSON malformado. Os testes não aceitam 500 como sucesso.

## Limitações e diagnóstico

- ECONNREFUSED: confirmar que a API está a executar e que baseUrl corresponde ao endereço do terminal.
- Erro de ligação PostgreSQL: verificar porta, base, utilizador e credenciais.
- public.artigo inexistente: preparar o esquema da base usada pela API. Não basta executar os testes xUnit.
- Cenários adiados e removidos desta coleção: nome duplicado (409) e quantidade inválida (422). Nas execuções anteriores devolviam 500; o tratamento dessas respostas fica pendente para trabalho posterior. A remoção dos testes não corrige esses comportamentos.
- A coleção herda a autenticação configurada na coleção. O contrato exige Administrador:Web; quando a autenticação estiver implementada, configurar Authorization > Bearer Token com um token de teste válido. Não exportar tokens reais.
- Não estão cobertos 401/403, 404 com ID inexistente nem alteração de unidade com/sem referências. Esses cenários exigem autenticação e/ou dados de teste controlados; TemReferenciasAsync estava por implementar no código inspecionado. Esta coleção não certifica integralmente o contrato nem substitui os critérios de aceitação da issue.

## Validação do artefacto

JSON e sintaxe dos scripts JavaScript verificados durante a geração. Os pedidos não foram executados contra a API pelo assistente. O resultado funcional deve ser confirmado no Postman.
