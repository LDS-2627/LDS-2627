import { eUnidadeMedida } from '../../../models/catalogo';
import { Artigo } from '../../../models/inventario';
import { CriarLicitacao } from '../../../models/licitacoes';
import { validarQuantidade } from '../../../shared/politica-quantidade';

export function idLicitacaoValido(id: string): boolean {
  return /^[1-9]\d{0,18}$/.test(id) && BigInt(id) <= 9223372036854775807n;
}

export function validarCriacao(
  artigo: Artigo | null,
  quantidade: string,
  prazo: string,
  agora = Date.now(),
): { pedido: CriarLicitacao; erro?: never } | { erro: string; pedido?: never } {
  if (!artigo?.ativo || !eUnidadeMedida(artigo.unidade)) {
    return { erro: 'Selecione um artigo ativo.' };
  }
  const resultado = validarQuantidade(quantidade, artigo.unidade);
  if (!resultado.valida) return { erro: resultado.mensagem };
  if (!/[1-9]/.test(resultado.quantidade))
    return { erro: 'A quantidade tem de ser superior a zero.' };
  const data = new Date(prazo);
  if (!prazo || !Number.isFinite(data.getTime()) || data.getTime() <= agora) {
    return { erro: 'Indique uma data e hora futuras para o prazo de submissão.' };
  }
  return {
    pedido: {
      artigoId: artigo.id,
      quantidadePretendida: resultado.quantidade,
      prazoSubmissao: data.toISOString(),
    },
  };
}
