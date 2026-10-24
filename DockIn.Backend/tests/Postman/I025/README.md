# I025 — Alocação de stock no Postman

## Preparação

1. Arrancar o PostgreSQL de desenvolvimento com o esquema atual e a API:

```powershell
dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5040
```

2. A base de dados tem de ter:
   - um lote de um artigo em Unidade (`loteUnidade`) e um lote de um artigo em Litro (`loteLitro`), com stock nas localizações `localizacaoA` e `localizacaoB` do mesmo armazém;
   - uma localização inativa desse armazém (`localizacaoInativa`) e uma localização de outro armazém (`localizacaoOutroArmazem`).
3. Importar `DockIn-I025.postman_collection.json` e, em Variables, configurar `baseUrl`, as credenciais do administrador e do gestor e os IDs acima.

## Execução

Executar a coleção completa, por ordem, no Collection Runner. A preparação (pedidos 01–07) cria o gestor se não existir, consulta as quantidades atuais e cria uma localização vazia de teste por execução. Os pedidos 30–33 devolvem o stock movimentado, por isso a coleção termina com as quantidades iniciais.

Não executar em paralelo sobre os mesmos lotes. Se a execução for interrompida, consultar o stock antes de repetir.

## Cobertura

| Pedidos | Verificação |
| --- | --- |
| 10–11 | Sem token → 401; Gestor no Mobile → 403 (a alocação é só Web). |
| 20–27 | Quantidade zero, origem igual ao destino, precisão da unidade, quantidade acima da disponível, destino inativo, destino noutro armazém e lote ausente na origem → 422. |
| 28–29 | Lote ou localização de origem inexistentes → 404. |
| 30–33 | Alocação válida: a origem diminui e o destino aumenta na mesma quantidade, o destino é criado a zero quando não existia e o total do lote não muda. |
