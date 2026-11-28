import { UnidadeMedida } from './catalogo';
import { Id, Instante, Quantidade } from './tipos-api';

export interface CriarLicitacao {
  artigoId: Id;
  quantidadePretendida: Quantidade;
  prazoSubmissao: Instante;
}

export interface EncerrarLicitacao {
  justificacao: string;
  propostaSelecionadaId: Id | null;
}

export interface Licitacao extends CriarLicitacao {
  id: Id;
  nomeArtigo: string;
  unidade: UnidadeMedida;
  criadaPorId: Id;
  dataCriacao: Instante;
  estado: 'Aberto' | 'Encerrado';
  encerradaPorId: Id | null;
  dataEncerramento: Instante | null;
  justificacaoEncerramento: string | null;
  propostaSelecionadaId: Id | null;
}

export interface Proposta {
  id: Id;
  licitacaoId: Id;
  licitadorId: Id;
  valorTotal: string;
  prazoEntregaDias: number;
  dataSubmissao: Instante;
  selecionada: boolean;
}
