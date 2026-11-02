INSERT INTO public.armazem (id, nome, ativo) VALUES (10,'Norte',true),(20,'Sul',false);
INSERT INTO public.localizacao (id, armazem_id, codigo, tipo, ativa) VALUES
    (101,10,'A','Zona',true),(102,10,'B','Rack',false),(103,10,'Vazio','Zona',true),(201,20,'B%_','Zona',true);
INSERT INTO public.artigo (id, nome, unidade_codigo, nivel_minimo_stock, ativo, requer_validade) VALUES
    (100,'Caixas','Unidade',0,true,false),(101,'Farinha','Quilograma',0,false,true),
    (102,'Óleo','Litro',1.125,true,false),(103,'Sem stock','Caixa',0,true,false),
    (104,'Caixas especiais','Unidade',0,true,false);
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade) VALUES
    (200,100,10,'L-1',NULL),(201,100,10,'L-2',NULL),(202,101,10,'FAR-2026','2026-01-01'),
    (203,102,20,'OL-2026','2027-01-01'),(204,102,20,'OL-SEM-DATA',NULL);
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao) VALUES
    (1,101,200,3,9007199254740993),(2,101,201,5,1),(3,101,202,1.250,2),
    (4,102,200,0,0),(5,201,203,999999999999999.999,9223372036854775807),(6,201,204,0.001,3);
