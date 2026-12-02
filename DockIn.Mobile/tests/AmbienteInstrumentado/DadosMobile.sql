INSERT INTO public.armazem (id, nome, ativo) VALUES (10,'Mobile Norte',true),(20,'Mobile Sul',true);
INSERT INTO public.localizacao (id, armazem_id, codigo, tipo, ativa) VALUES
    (101,10,'C01','Prateleira',true),
    (102,10,'ZERO','Prateleira',false),
    (103,10,'VAZIA','Zona',true),
    (201,20,'C01','Zona',true),
    (9007199254740993,10,'PRECISAO','Zona',true);
INSERT INTO public.artigo (id, nome, unidade_codigo, nivel_minimo_stock, ativo, requer_validade) VALUES
    (100,'Luvas Mobile','Unidade',0,true,false),
    (101,'Oleo Mobile','Litro',0,true,false);
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade)
    SELECT serie, 100, 10, 'MOB-LOTE-' || serie, NULL FROM generate_series(200,211) AS serie;
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade) VALUES
    (300,100,10,'MOB-ZERO',NULL),(301,100,20,'MOB-SUL',NULL),(302,101,10,'MOB-PRECISAO',NULL);
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao)
    SELECT 9007199254740993 + serie - 200, 101, serie, 10, 0 FROM generate_series(200,211) AS serie;
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao) VALUES
    (30,102,300,0,0),(31,201,301,7,0),(32,9007199254740993,302,0.001,9007199254740993);

-- Alertas (F009, F010): datas relativas à data UTC do servidor, numa localização própria.
INSERT INTO public.localizacao (id, armazem_id, codigo, tipo, ativa) VALUES (104,10,'ALERTAS','Zona',true);
INSERT INTO public.artigo (id, nome, unidade_codigo, nivel_minimo_stock, ativo, requer_validade) VALUES
    (110,'Alerta Abaixo','Litro',10,true,false),
    (111,'Alerta Igual','Litro',10,true,false),
    (112,'Alerta Acima','Litro',10,true,false),
    (113,'Alerta Minimo Zero','Litro',0,true,false),
    (114,'Iogurte Validade','Unidade',0,true,true);
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade) VALUES
    (310,110,10,'MOB-ABAIXO',NULL),(311,111,10,'MOB-IGUAL',NULL),(312,112,10,'MOB-ACIMA',NULL);
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade)
    SELECT id, 114, 10, referencia, (now() AT TIME ZONE 'UTC')::date + dias
    FROM (VALUES (320,'MOB-VAL-ONTEM',-1),(321,'MOB-VAL-HOJE',0),(322,'MOB-VAL-30',30),
        (323,'MOB-VAL-31',31),(324,'MOB-VAL-ZERO',-1)) AS lotes(id, referencia, dias);
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao) VALUES
    (40,104,310,9.999,0),(41,104,311,10,0),(42,104,312,10.001,0),
    (43,104,320,5,0),(44,104,321,5,0),(45,104,322,5,0),(46,104,323,5,0),(47,104,324,0,0);

-- Ajuste com contagem igual ao saldo em Litro (F014 / TC-ST-MOB-STK-014).
INSERT INTO public.lote (id, artigo_id, armazem_id, referencia, validade) VALUES (330,101,10,'MOB-AJUSTE-2L',NULL);
INSERT INTO public.stock_localizacao (id, localizacao_id, lote_id, quantidade, versao) VALUES (48,104,330,2.000,0);
