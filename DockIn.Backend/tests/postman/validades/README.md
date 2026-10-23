# I028 — Testes Postman de alertas de validade

1. Iniciar a API e importar `postman_collection.json` no Postman.
2. Configurar `baseUrl` e os tokens de sessão nas variáveis da coleção. Os tokens têm de corresponder a sessões válidas, exceto `tokenInvalido`.
3. Executar os pedidos. O contrato devolve `classificacao` (`Expirado` ou `Proximo`), **não** a propriedade `expirado`.
4. Para os testes C#, executar `dotnet test DockIn.Backend.sln` a partir da pasta `DockIn.Backend`.

**Nota:** Não foi possível executar `dotnet test` neste ambiente, por ausência do SDK .NET. Os testes Postman também requerem uma API em execução.
