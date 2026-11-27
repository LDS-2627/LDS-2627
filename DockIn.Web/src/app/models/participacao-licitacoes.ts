import { UnidadeMedida } from './catalogo';
import { Id, Instante, Quantidade } from './tipos-api';

// Participação do Licitador nas licitações (F016, F017, F019), ecrãs W-LIC-01 a W-LIC-04.
// Segue o backend e a DA v05: cada licitação tem um único artigo e não identifica armazém.

export type EstadoLicitacao = 'Aberto' | 'Encerrado';

// Valor monetário em EUR, em texto, com até 2 casas decimais (contrato da API, secção 1.1).
export type Valor = string;

// GET /licitacoes-abertas e GET /licitacoes-abertas/{id}. Não traz dados internos nem propostas.
export interface LicitacaoAberta {
  id: Id;
  artigoId: Id;
  nomeArtigo: string;
  unidade: UnidadeMedida;
  quantidadePretendida: Quantidade;
  prazoSubmissao: Instante;
  estado: EstadoLicitacao;
}

// Corpo de POST /licitacoes/{id}/propostas. O prazo de entrega é um inteiro de dias (> 0)
// e tem de seguir como número: a API recusa-o em texto.
export interface NovaProposta {
  valorTotal: Valor;
  prazoEntregaDias: number;
}

// GET /minhas-propostas e resposta da submissão. Só devolve as propostas do próprio Licitador.
export interface MinhaProposta {
  id: Id;
  licitacaoId: Id;
  licitadorId: Id;
  valorTotal: Valor;
  prazoEntregaDias: number;
  dataSubmissao: Instante;
  selecionada: boolean;
}

// GET /minhas-participacoes. Indica só se alguma proposta do próprio foi selecionada,
// sem dados de outros licitadores nem a justificação do encerramento.
export interface Participacao {
  licitacaoId: Id;
  artigoId: Id;
  nomeArtigo: string;
  unidade: UnidadeMedida;
  quantidadePretendida: Quantidade;
  prazoSubmissao: Instante;
  estado: EstadoLicitacao;
  dataEncerramento: Instante | null;
  algumaPropostaMinhaSelecionada: boolean;
}

// A API recusa propostas a partir do instante do prazo (instante UTC >= prazoSubmissao).
// Terminar o prazo não encerra a licitação: ela pode continuar no estado Aberto.
// O relógio entra por parâmetro para os testes o controlarem.
export function prazoTerminado(prazoSubmissao: Instante, agora: Date): boolean {
  return agora.getTime() >= Date.parse(prazoSubmissao);
}

// Resultado de uma proposta no ecrã W-LIC-04. Enquanto a licitação não está encerrada,
// a proposta está pendente, mesmo que o prazo já tenha terminado.
export type ResultadoProposta = 'Pendente' | 'Selecionada' | 'Não selecionada';

export function resultadoProposta(
  proposta: MinhaProposta,
  licitacaoEncerrada: boolean,
): ResultadoProposta {
  if (!licitacaoEncerrada) return 'Pendente';
  return proposta.selecionada ? 'Selecionada' : 'Não selecionada';
}

// Paginação comum às consultas do Licitador.
export interface PaginaPedida {
  numeroPagina: number;
  tamanhoPagina: number;
}
