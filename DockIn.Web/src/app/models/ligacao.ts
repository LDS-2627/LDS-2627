import { Id } from './tipos-api';

// Ligação não direcionada entre duas localizações do mesmo armazém (F003).
// Contrato da API, secção 4.3. A API guarda sempre o par com localizacaoAId < localizacaoBId.
export interface Ligacao {
  armazemId: Id;
  localizacaoAId: Id;
  localizacaoBId: Id;
}

// Filtros de GET /ligacoes.
export interface FiltroLigacoes {
  numeroPagina: number;
  tamanhoPagina: number;
  armazemId?: Id;
}

// Põe o par de IDs pela ordem que a API exige (A < B). Os IDs são texto de 64 bits:
// o BigInt serve só para comparar, sem converter para number nem fazer contas.
export function parCanonico(origemId: Id, destinoId: Id): [Id, Id] {
  return BigInt(origemId) <= BigInt(destinoId) ? [origemId, destinoId] : [destinoId, origemId];
}
