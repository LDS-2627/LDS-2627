import { Id } from './tipos-api';

// Localização de um armazém, gerida pelo Administrador (F003). Contrato da API, secção 4.2.
// A API devolve o ID em "localizacaoId" e o estado em "ativo" (LocalizacaoDto do backend).
export interface Localizacao {
  localizacaoId: Id;
  armazemId: Id;
  codigo: string;
  tipo: string;
  ativo: boolean;
}

// Corpo de PUT /localizacoes/{id}. O armazém de uma localização não se altera.
export interface DadosLocalizacao {
  codigo: string;
  tipo: string;
}

// Corpo de POST /localizacoes. O código é único dentro do armazém.
export interface NovaLocalizacao extends DadosLocalizacao {
  armazemId: Id;
}

// Filtros de GET /localizacoes. Atenção: aqui o filtro chama-se "ativa", não "ativo".
// Sem "ativa", a API devolve ativas e inativas. A API não tem pesquisa por texto.
export interface FiltroLocalizacoes {
  numeroPagina: number;
  tamanhoPagina: number;
  armazemId?: Id;
  ativa?: boolean;
}
