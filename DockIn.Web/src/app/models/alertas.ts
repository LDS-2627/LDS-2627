import { Id, Pagina, Quantidade } from './tipos-api';

// Uma linha de GET /alertas/validade (F009): um lote numa localização, sempre com quantidade > 0.
export interface AlertaValidade {
  loteId: Id;
  artigoId: Id;
  nomeArtigo: string;
  referenciaLote: string;
  validade: string; // AAAA-MM-DD
  armazemId: Id;
  localizacaoId: Id;
  codigoLocalizacao: string;
  unidade: string;
  quantidade: Quantidade;
  expirado: boolean;
}

// A política (data de referência e antecedência) é decidida pelo servidor.
export interface PaginaValidades extends Pagina<AlertaValidade> {
  dataReferencia: string;
  antecedenciaDias: number;
}

// Uma linha de GET /alertas/stock-baixo (F010): um artigo com o total abaixo do mínimo.
export interface AlertaStockBaixo {
  artigoId: Id;
  nomeArtigo: string;
  unidade: string;
  totalDisponivel: Quantidade;
  nivelMinimoStock: Quantidade;
}
