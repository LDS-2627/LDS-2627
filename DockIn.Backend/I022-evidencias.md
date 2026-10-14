# I022 — Implementar localizações e ligações

## Correspondência aos critérios N9 do Backlog v04

| Critério | Implementação | Testes escritos |
|---|---|---|
| Associação a armazém existente | Application exige armazém; FK na persistência | ArmazemInvalidoNaoCriaLocalizacao |
| Identificação, tipo e estado guardados/consultáveis | Entidade, EF e endpoints GET/POST/PUT | CriacaoNormalizaTextoEMantemEstadoAtivo; DadosPersistidosCodigoDuplicadoEUnicidadePorArmazem |
| Ligações duplicadas/entre armazéns diferentes recusadas | Par A<B, verificação de duplicado, PK e FKs compostas | LigacaoInversaDuplicadaRecusada; ArmazensDiferentesNaoCriamLigacao; testes PostgreSQL |
| Estados e permissões respeitados | Armazém ativo para alterações; política AdministradorWeb | ArmazemInativoImpedeEdicaoEEstado; SemAutenticacaoRecebe401; PerfilOuPlataformaErradosRecebem403 |
| Operações inválidas sem registos parciais | Validação prévia; transação serializável com rollback | OperacoesInvalidasNaoPersistemAssociacoes; DuasCriacoesConcorrentesNaoPersistemCodigoDuplicado |

Os testes de aplicação usam um substituto da persistência; os HTTP usam autenticação exclusiva de testes. Apenas os testes PostgreSQL demonstram persistência e transações quando executados numa base configurada.

## Evidências ainda a produzir pela execução real

- Commit/branch e Merge Request associados à I022.
- Log de compilação e relatórios de execução dos quatro projetos de testes.
- Cobertura e análise estática aplicáveis.
- Pedidos/respostas reais e consulta dos dados PostgreSQL persistidos.
- Identificação da versão/commit testado, revisão e auditoria.

O ZIP contém o código e os testes, mas não comprova esses resultados nem os registos de autorização/aceitação. Nada foi publicado ou integrado no GitLab por esta entrega.
