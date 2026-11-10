// IDs de 64 bits, versões e quantidades viajam como texto para não perder precisão
// (contrato da API, secção 1.1). Nunca converter para number.
export type Id = string;
export type Quantidade = string;
export type Instante = string;

export interface Pagina<T> {
  itens: T[];
  numeroPagina: number;
  tamanhoPagina: number;
  total: string;
}

// Corpo de erro devolvido pela API (contrato da API, secção 11).
export interface Problema {
  codigo: string;
  mensagem: string;
  traceId?: string;
  erros?: Record<string, string[]>;
}
