import { Quantidade } from './tipos-api';

// Catálogo fixo de unidades de medida (F004, contrato da API — GET /catalogo/unidades).
// Não há conversões entre unidades: cada uma só define quantas casas decimais aceita.
export type UnidadeMedida = 'Unidade' | 'Caixa' | 'Quilograma' | 'Litro';

export const CASAS_DECIMAIS: Readonly<Record<UnidadeMedida, number>> = {
  Unidade: 0,
  Caixa: 0,
  Quilograma: 3,
  Litro: 3,
};

export const UNIDADES_MEDIDA = Object.keys(CASAS_DECIMAIS) as readonly UnidadeMedida[];

export function eUnidadeMedida(valor: string): valor is UnidadeMedida {
  return (UNIDADES_MEDIDA as readonly string[]).includes(valor);
}

// Corpo de POST /catalogo/artigos e de PUT /catalogo/artigos/{id}.
// requerValidade é sempre enviado: não tem valor por omissão.
export interface DadosArtigo {
  nome: string;
  descricao: string | null;
  unidade: UnidadeMedida;
  requerValidade: boolean;
  nivelMinimoStock: Quantidade;
}

// Filtros de GET /catalogo/artigos. Sem "ativo", a API devolve ativos e inativos.
export interface FiltroArtigos {
  numeroPagina: number;
  tamanhoPagina: number;
  pesquisa?: string;
  ativo?: boolean;
}
