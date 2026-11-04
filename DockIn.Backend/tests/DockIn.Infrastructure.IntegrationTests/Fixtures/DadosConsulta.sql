INSERT INTO public.armazem (id, nome, ativo)
VALUES (10, 'Norte', true),
       (20, 'Sul', true);
INSERT INTO public.localizacao (id, armazem_id, codigo, tipo, ativa)
VALUES (101, 10, 'A', 'Zona', true),
       (102, 10, 'B', 'Rack', false),
       (103, 10, 'C', 'Piso', true),
       (104, 10, 'D', 'Zona', true),
       (105, 20, 'E', 'Zona', true);
INSERT INTO public.ligacao_localizacao (localizacao_a_id, localizacao_b_id, armazem_id)
VALUES (101, 102, 10),
       (102, 103, 10);
INSERT INTO public.artigo (id, nome, unidade_codigo, nivel_minimo_stock, ativo, requer_validade)
VALUES (100, 'Caixas', 'Unidade', 0, true, false),
       (101, 'Farinha', 'Quilograma', 0, false, true);
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade)
VALUES (200, 100, 10, 'L1', NULL),
       (201, 100, 10, 'L2', NULL),
       (202, 101, 10, 'L3', '2026-10-14');
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao)
VALUES (1, 101, 200, 3, 9007199254740993),
       (2, 101, 201, 5, 1),
       (3, 101, 202, 1.250, 2),
       (4, 102, 200, 0, 0);
