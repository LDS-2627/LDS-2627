# Coleção Postman do backend DockIn

## Ficheiros de entrega

| Ficheiro | Finalidade |
|---|---|
| `m4-collection-postman-v02.json` | Coleção integrada em vigor (m4): a v01 mais a pasta I095 — licitações abertas do Gestor de Stock, localizações de um armazém e robustez (perfis numéricos, paginação extrema, último Administrador ativo) |
| `m3-collection-postman-v01.json` | Versão m3, mantida como histórico |
| `m3-environment-postman-v01.json` | Environment de exemplo; nome apresentado no Postman: `m3-environment-postman-v01` |
| `evidencias/revisao/` | Exportações de execução e identificação do commit e da coleção testados |

O environment passa a usar a nomenclatura oficial de entrega. Os nomes das variáveis e os valores do environment existente foram preservados. As contas são de teste; não substituir o ficheiro versionado por uma exportação com credenciais reais de produção.

## Executar a coleção

1. Disponibilizar a base de dados de teste e a API com todas as rotas da coleção, incluindo histórico e participações.
2. Importar `m4-collection-postman-v02.json` e o environment. Selecionar o environment `m3-environment-postman-v01` e confirmar `baseUrl` para a API ligada.
3. Abrir **Run collection**, selecionar todas as pastas e executar uma iteração na ordem apresentada, desde **00 — Autenticação partilhada**.
4. Confirmar os resultados e exportar a execução para `evidencias/revisao/`, identificando o commit do backend e a versão da coleção.

No Newman, a partir desta pasta:

```powershell
newman run m4-collection-postman-v02.json `
    -e m3-environment-postman-v01.json `
    -r cli,json `
    --reporter-json-export evidencias/revisao/execucao-newman.json
```

O comando requer Newman instalado. Não publicar uma exportação bruta com passwords, cookies ou tokens; ocultar esses valores mantendo resultados, asserções e identificação da execução. As credenciais omitidas de uma evidência não devem alterar a coleção de origem, cujo hash deve ser registado.

## Ordem e pré-requisitos entre pastas

A coleção verifica fluxos integrados, pelo que a ordem é uma condição de execução explícita. **A execução isolada de pastas dependentes não é um modo suportado desta coleção.** Não se tenta recriar silenciosamente dados de negócio noutras pastas nem se considera uma preparação em falta como um teste aprovado.

Todas as pastas funcionais dependem dos logins da pasta 00. Existem ainda estas dependências de dados:

| Pasta | Preparação anterior necessária | Dados reutilizados |
|---|---|---|
| I022 | I021 | Armazém criado e reativado |
| I031 | I021 e I022 | Armazém e localização |
| I032 | I021 | Armazém |
| I033 | I021 e I022 | Armazém e localização |
| I038 | I037 | Artigo e sessões necessários à preparação de histórico/participações |

A pasta I095 é autónoma: faz os próprios logins a partir do environment e cria o armazém, a localização e as contas de que precisa. O caso «último Administrador ativo → 409» só é executado quando a base tem exatamente um Administrador ativo; caso contrário, o pedido de contagem assinala-o como ignorado e o Runner salta os dois pedidos de 409 (o caso continua coberto pelo teste de integração `TC-IT-ACC-9503`).

As restantes pastas criam os cenários específicos de que precisam depois da autenticação partilhada. Os casos que exigem dados de precisão, saldos ou permissões particulares mantêm preparação própria.

O primeiro login inicia um contexto local da execução e limpa os marcadores de preparação. As pastas validam os pré-requisitos nesse contexto. Se uma pasta dependente for selecionada isoladamente, o pedido não é enviado e é apresentada a mensagem **PREPARACAO_NECESSARIA**, indicando a ordem correta. Voltar a executar a coleção completa desde 00; IDs e tokens guardados de uma execução antiga não satisfazem esta guarda.

Os marcadores apenas indicam que uma pasta terminou nesta execução. A aprovação funcional é determinada pelas asserções e pelos resultados finais do Runner/Newman, não pelos marcadores.

## Resultados e evidências

A coleção v02 tem 519 pedidos (491 da v01 e 28 da I095); o número de asserções é uma métrica distinta. A passagem completa exige todos os pedidos previstos executados, ausência de falhas e ausência de testes ignorados/não executados. Se as rotas da API não estiverem disponíveis e a I038 for ignorada, essa execução não demonstra aprovação integral.

Cada evidência identifica o SHA do backend, os hashes da coleção/environment, a data, os totais e os resultados. Uma alteração ao JSON ou ao environment exige nova execução para que a evidência corresponda aos ficheiros entregues. Não editar exportações antigas para lhes atribuir hashes de ficheiros novos.

A correspondência do commit com a versão oficial `m3-v01` deve ser confirmada na entrega. A existência de um relatório aprovado não substitui essa identificação.
