# I038 — Histórico e participações

Coleção `DockIn-I038.postman_collection.json`: 32 pedidos ordenados, com asserções de status, resultados, paginação e confidencialidade. Executar uma iteração por ordem. Os pedidos de negócio são apenas GET; os três POST criam sessões de autenticação. A coleção não prepara nem altera licitações ou propostas.

## Preparação

Usar uma base de dados dedicada a testes com as migrações atuais aplicadas e a API em execução. As contas devem estar ativas: um `GestorStock` e dois `Licitador` (A/B), todos na Web. Configurar `baseUrl`, `emailGestor`, `passwordGestor`, `emailLicitadorA`, `passwordLicitadorA`, `emailLicitadorB` e `passwordLicitadorB` no Postman ou num ambiente local, sem guardar credenciais reais no Git.

Preparar os seguintes processos, com IDs distintos, e preencher as variáveis correspondentes:

| Variável | Estado | Propostas e resultado |
|---|---|---|
| `selecionadaId` | Encerrado | Duas propostas de A e uma de B; selecionada uma de A |
| `semSelecaoId` | Encerrado | Proposta de A, sem proposta de B; sem seleção |
| `outraSelecionadaId` | Encerrado | Propostas de A e de B; selecionada a de B |
| `abertaId` | Aberto | Proposta de A; prazo futuro ou expirado, sem encerramento manual |
| `alheiaId` | Encerrado | Só B participou; sem seleção |
| `inexistenteId` | Inexistente | ID positivo que não exista; por omissão `9223372036854775807` |

Os quatro processos encerrados devem ser os únicos da base de teste; A deve ter exatamente as três participações encerradas descritas. A coleção compara totais exatos e deteta duplicação por múltiplas propostas. É possível preparar os dados através dos endpoints existentes de criação de licitações, submissão de propostas e encerramento (coleções I035/I036 e `licitacao/encerramento.postman_collection.json`). A fixture `HistoricoLicitacoesApiFactory` cria automaticamente este mesmo cenário em PostgreSQL descartável para os testes C#.

## Executar

Importar a coleção, preencher variáveis, abrir Collection Runner e executar por ordem. Os Bearer tokens são obtidos pelos logins e guardados nas variáveis de coleção durante a execução. Não há tokens ou palavras-passe reais no ficheiro versionado.

Com Newman instalado e um ambiente local preenchido:

```powershell
newman run tests/Postman/I038/DockIn-I038.postman_collection.json -e .local/I038.postman_environment.json --reporters cli,json --reporter-json-export .local/I038-resultados.json
```

Guardar o relatório JSON fora do Git: inclui pedidos, respostas e tokens da sessão de teste. O ambiente local e os resultados não são fornecidos com credenciais reais.

## Cobertura

- Gestor: histórico apenas de encerradas; paginação válida, inválida e depois do fim; participação e detalhe proibidos.
- Licitador A: apenas as próprias participações encerradas, sem duplicados; seleção própria, alheia e ausência de seleção; detalhe; abertas, alheias e inexistentes devolvem `404`; histórico reservado ao Gestor.
- Licitador B: o mesmo processo tem o resultado de seleção correspondente à sua identidade; não acede à participação exclusiva de A.
- Sem sessão: `401` em histórico, participações e detalhe.
- A lista e o detalhe do Licitador têm uma lista fechada de campos permitidos: nenhuma justificação interna, proposta alheia ou identificação de concorrente é aceite.

As rotas são `/licitacoes/historico`, `/minhas-participacoes` e `/minhas-participacoes/{id}`. Após D02 a rota de participações corresponde à API documentada; não se usa `/propostas/minhas-participacoes`. O ID do detalhe é o da licitação.

O histórico usa `pagina`/`tamanho` e recusa paginação inválida com `422` (`PedidoInvalidoException`); as participações usam `numeroPagina`/`tamanhoPagina` e respondem `400` (`ArgumentException`). As expectativas refletem os serviços e o middleware atuais. Não se alterou a política de erros de outras funcionalidades no âmbito de D03.

Os testes HTTP C# acrescentam verificação de perfil/plataforma, Gestor diferente do criador, conta sem participações, ordenação, limite 100 e offset inválido. Ver `tests/I038/correcoes.md` para o mapeamento e os resultados da execução.
