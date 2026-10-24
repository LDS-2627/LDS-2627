# I032 — Saídas de stock no Postman

## Preparação

1. Usar uma base de dados dedicada a testes, com o esquema atual e os dados de catálogo, lotes e localizações indicados abaixo.
2. Executar `preparar-stock.sql` nessa base antes de cada execução completa. O script valida os dados necessários e repõe apenas três existências; não elimina movimentos. Não executar sobre inventário real.
3. Importar novamente `DockIn-I032.postman_collection.json` no Postman para utilizar os scripts atualizados.
4. Configurar `baseUrl`, `emailAdmin` e `passwordAdmin`, bem como as credenciais de teste do Operador e do Gestor. As contas existentes devem ter os perfis correspondentes e estar ativas.
5. Executar a coleção completa, por ordem, no Collection Runner. Não executar outras operações de stock em paralelo.

Os dados necessários são:

| Localização | Lote | Unidade do artigo | Stock reposto |
|---|---|---|---:|
| 1 | 1 | Unidade | 100 |
| 1 | 2 | Litro | 12,500 |
| 3, inativa | 1 | Unidade | 5 |

As localizações 1 e 3 devem pertencer ao armazém do lote 1; a localização 1 deve também pertencer ao armazém do lote 2. A localização 2 existe, mas não contém o lote 2. Os identificadores 999 de lote e localização devem estar ausentes.

Se executares o SQL por `psql`, utiliza `-v ON_ERROR_STOP=1` para interromper em caso de preparação inválida.

## O que foi corrigido

- Os pedidos 06–08 consultam o stock real antes dos cenários de saída. Se faltar stock ou a preparação estiver incorreta, o Runner termina com uma asserção que indica a preparação necessária.
- O pedido 30 retira uma quantidade parcial calculada a partir do saldo consultado; as verificações deixam de pressupor sempre uma resultante de 70.
- Os pedidos de Litro e localização inativa verificam a redução relativamente ao saldo consultado.
- O pedido 34 retira o saldo restante calculado, em vez de tentar retirar sempre 70 unidades.
- O identificador do comprovativo é limpo no início e só é guardado após uma criação bem-sucedida. Uma falha na criação interrompe a sequência, evitando consultar um movimento de outra execução.
- O pedido de quantidade excessiva usa o saldo consultado mais uma unidade, em vez do valor fixo 1000.
- Foi removida da descrição anterior a reposição que apagava todos os movimentos da base.

A coleção continua a consumir stock e termina com o lote 1/localização 1 a zero. Por isso, a consulta inicial não dispensa a reposição antes de repetir. As variáveis calculadas existem para permitir verificar a resposta contra o saldo real, não para aceitar uma recusa num cenário de sucesso.

## Contrato

- Os pedidos enviam `localizacaoId`, `loteId` e `quantidade` como strings, e a resposta devolve `id`, `stockLocalizacaoId`, `utilizadorId` e `quantidadeResultante` como strings, `tipo` como texto e `data` em UTC terminada em `Z` (documentação da API §1.1).
- Quantidade zero, negativa ou com precisão a mais para a unidade dá 422 `ENTIDADE_IMPROCESSAVEL`.
- Quantidade superior ao stock da localização dá 409 `CONFLITO` (caso `STOCK_INSUFICIENTE` do catálogo §11). O código específico no corpo depende do tratamento global de erros, que não pertence a esta issue.

## Limites

A validação dos scripts da coleção não substitui a execução contra a API e PostgreSQL reais.
