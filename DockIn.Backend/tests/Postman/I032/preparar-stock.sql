-- Apenas para uma base de dados dedicada a testes.
-- Executar antes de cada execução completa da coleção I032.
-- Repõe três existências conhecidas; não elimina movimentos ou outros stocks.
BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM public.lote lote
        JOIN public.artigo artigo ON artigo.id = lote.artigo_id
        JOIN public.localizacao local ON local.id = 1
        WHERE lote.id = 1 AND artigo.unidade_codigo = 'Unidade'
          AND lote.armazem_id = local.armazem_id
    ) OR NOT EXISTS (
        SELECT 1
        FROM public.lote lote
        JOIN public.artigo artigo ON artigo.id = lote.artigo_id
        JOIN public.localizacao local ON local.id = 1
        WHERE lote.id = 2 AND artigo.unidade_codigo = 'Litro'
          AND lote.armazem_id = local.armazem_id
    ) OR NOT EXISTS (
        SELECT 1
        FROM public.lote lote
        JOIN public.localizacao local ON local.id = 3
        WHERE lote.id = 1 AND lote.armazem_id = local.armazem_id
          AND local.ativa = false
    ) THEN
        RAISE EXCEPTION 'Preparar os lotes 1 (Unidade) e 2 (Litro), a localização 1 e a localização 3 inativa, no armazém dos respetivos lotes.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM public.localizacao WHERE id = 2)
       OR EXISTS (SELECT 1 FROM public.stock_localizacao WHERE localizacao_id = 2 AND lote_id = 2)
       OR EXISTS (SELECT 1 FROM public.lote WHERE id = 999)
       OR EXISTS (SELECT 1 FROM public.localizacao WHERE id = 999) THEN
        RAISE EXCEPTION 'Dados incompatíveis com os cenários negativos: localização 2 deve existir sem lote 2; lote e localização 999 devem estar ausentes.';
    END IF;
END $$;

INSERT INTO public.stock_localizacao AS stock
    (localizacao_id, lote_id, quantidade, versao)
VALUES
    (1, 1, 100, 0),
    (1, 2, 12.500, 0),
    (3, 1, 5, 0)
ON CONFLICT (localizacao_id, lote_id) DO UPDATE
SET quantidade = EXCLUDED.quantidade,
    versao = stock.versao + 1;

COMMIT;
