# I035 — Consulta de licitações abertas

Coleção `DockIn-I035.postman_collection.json`, com pedidos numerados e scripts por pedido, seguindo os modelos I025/I031. A coleção existente em `tests/postman/licitacao` cobre a criação da I034 e não foi alterada.

## Preparação

1. Iniciar a API e uma base de testes com as migrations aplicadas. O endereço predefinido é `http://localhost:5040`; ajustar `baseUrl` se necessário.
2. Importar a coleção no Postman e preencher as Variables:

| Variáveis | Valor necessário |
| --- | --- |
| `emailLicitador`, `passwordLicitador` | Conta Licitador ativa na Web. |
| `emailGestor`, `passwordGestor` | Conta GestorStock ativa; usada na Web e no Mobile. |
| `emailAdmin`, `passwordAdmin` | Conta Administrador ativa na Web. |
| `emailOperador`, `passwordOperador` | Conta Operador ativa no Mobile. |
| `licitacaoAbertaId` | ID de uma licitação existente no estado Aberto. |
| `licitacaoEncerradaId` | ID de uma licitação existente no estado Encerrado. |
| `licitacaoInexistenteId` | ID positivo confirmado como inexistente. |

Os IDs devem ser strings de inteiros positivos e distintos. Tokens e respostas de referência são guardados automaticamente. Não configurar variáveis de ambiente com os mesmos nomes, pois podem sobrepor os valores da coleção.

O conjunto de dados deve conter pelo menos uma licitação aberta e uma encerrada. Não alterar esses dados durante a execução: os testes comparam páginas e detalhe entre pedidos. O ensaio de página distante pressupõe menos de 214748364600 licitações abertas.

## Execução

Executar os **28 pedidos por ordem**, numa única iteração do Collection Runner. O primeiro pedido limpa os tokens e respostas de referência da execução anterior. Falhas nas verificações interrompem a sequência no Runner.

A coleção apenas autentica contas e consulta licitações. Não cria, encerra ou elimina licitações e não necessita de SQL de preparação. As autenticações criam sessões persistentes; a coleção não as revoga automaticamente. Utilizar contas de teste e não guardar credenciais ou tokens no Git.

## Verificações

| Pedidos | Cenários |
| --- | --- |
| 01–05 | Autenticação dos perfis e plataformas necessários. |
| 06–07 | Listagem e detalhe públicos: apenas estado Aberto, campos públicos exatos, IDs e quantidades como strings, unidade textual e prazo UTC. |
| 08–10 | Páginas de tamanho um, ordenação crescente por ID, total preservado e página distante vazia com deslocamento superior a int.MaxValue. |
| 11–12 | Detalhe encerrado ou inexistente devolve 404. |
| 13–19 | Página, tamanho e ID inválidos devolvem 400. |
| 20–22 | Ausência de autenticação ou token inválido devolve 401. |
| 23–27 | GestorStock Mobile/Web, Administrador e Operador sem acesso: 403; inclui recusa no detalhe. |
| 28 | O detalhe mantém os dados após as consultas e pedidos recusados. |

Cada pedido identifica o caso `TC-PM-I035-001` a `TC-PM-I035-028` na descrição. Os scripts verificam o envelope paginado existente (`itens`, `numeroPagina`, `tamanhoPagina`, `total`), sendo `total` string. IDs são comparados como strings, sem perda de precisão por conversão para Number.

Rotas utilizadas: `POST /auth/sessoes`, `GET /licitacoes-abertas` e `GET /licitacoes-abertas/{id}`. A policy `ConsultarLicitacoesAbertas` permite exclusivamente Licitador na Web. Referências de implementação: `LicitacoesAbertasController`, `LicitacaoService`, `LicitacaoMapper` e configuração de autenticação da branch I035. Esta coleção não valida submissão de propostas ou encerramento.

## Validação local

Verificados: leitura do JSON, 28 pedidos numerados, referências a variáveis declaradas, corpos JSON e sintaxe dos 29 scripts JavaScript. Estas verificações não executam pedidos HTTP.

A execução funcional contra a API fica pendente da configuração das credenciais e dos dados indicados. Não foram medidos cobertura de código ou resultados funcionais Postman nesta tarefa.
