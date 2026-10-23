# I028 — Alertas de validade

Importar `postman_collection.json` no Postman e configurar `baseUrl` e os tokens de acesso das contas de teste. Executar a API e garantir dados de validade adequados aos cenários antes de correr a coleção.

## Testes C# da I028

A partir de `DockIn.Backend`, executar:

```powershell
dotnet test DockIn.Backend.sln --filter "FullyQualifiedName~ConsultaValidades|FullyQualifiedName~PoliticaValidade|FullyQualifiedName~ValidadesHttp"
```

Os testes de integração PostgreSQL dependem de Docker/Testcontainers e das migrations necessárias ao esquema. Este pacote mantém os projetos de testes das restantes issues para preservar as dependências.

A compilação e execução não foram verificadas neste ambiente.
