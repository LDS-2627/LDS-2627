import { Id, Quantidade } from './tipos-api';

// Uma linha de GET /inventario/stock: a quantidade de um lote de um artigo numa localização.
export interface ExistenciaPesquisa {
  artigoId: Id;
  nomeArtigo: string;
  unidade: string;
  loteId: Id;
  referenciaLote: string;
  validade: string | null; // AAAA-MM-DD; null quando o artigo não exige validade
  armazemId: Id;
  localizacaoId: Id;
  codigoLocalizacao: string;
  quantidade: Quantidade;
}

// /localizacoes/{id}/stock (F005).
export interface LocalizacaoExistencias {
  localizacaoId: Id;
  armazemId: Id;
  codigo: string;
  ativa: boolean;
  temRegistos: boolean;
  temStock: boolean;
  existencias: ExistenciaLocalizacao[];
}

export interface ExistenciaLocalizacao {
  nomeArtigo: string;
  unidade: string;
  referenciaLote: string;
  validade: string | null;
  expirado: boolean;
  quantidade: Quantidade;
}

export interface Artigo {
  id: Id;
  nome: string;
  descricao: string | null;
  unidade: string;
  requerValidade: boolean;
  nivelMinimoStock: Quantidade;
  ativo: boolean;
}
