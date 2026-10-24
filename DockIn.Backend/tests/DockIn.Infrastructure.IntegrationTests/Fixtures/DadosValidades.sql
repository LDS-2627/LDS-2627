INSERT INTO public.armazem (id, nome, ativo) VALUES (10, 'Norte', false), (20, 'Sul', true);
INSERT INTO public.localizacao (id, armazem_id, codigo, tipo, ativa) VALUES (101,10,'A','Zona',true),(102,20,'B','Rack',false);
INSERT INTO public.artigo (id, nome, unidade_codigo, nivel_minimo_stock, ativo) VALUES (100,'Caixas','Unidade',0,true),(101,'Farinha','Quilograma',0,false);
INSERT INTO public.lote (id, artigo_id, referencia, validade) VALUES
(200,100,'EXP','2026-10-19'),(206,100,'EXP-SUL','2026-10-19'),(201,100,'HOJE','2026-10-20'),(202,101,'LIMITE','2026-11-19'),
(203,100,'FORA','2026-11-20'),(204,100,'SEM',NULL),(205,100,'ZERO','2026-10-19');
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao) VALUES
(1,101,200,2,1),(2,102,206,3,1),(3,101,201,1,1),(4,101,202,1.250,1),
(5,101,203,4,1),(6,101,204,3,1),(7,101,205,0,1);
