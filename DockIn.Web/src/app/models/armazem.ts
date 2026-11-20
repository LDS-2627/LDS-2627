import { Id } from './tipos-api';

// Armazém gerido pelo Administrador (F002). Contrato da API, secção 4.1.
export interface Armazem {
  id: Id;
  nome: string;
  descricao: string | null;
  ativo: boolean;
}

// Corpo de POST /armazens e de PUT /armazens/{id}.
export interface DadosArmazem {
  nome: string;
  descricao: string | null;
}

// Filtros de GET /armazens. Sem "ativo", a API devolve ativos e inativos.
export interface FiltroArmazens {
  numeroPagina: number;
  tamanhoPagina: number;
  pesquisa?: string;
  ativo?: boolean;
}
