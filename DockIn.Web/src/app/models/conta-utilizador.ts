import { Perfil } from './perfil';
import { Id } from './tipos-api';

// I063: as contas geridas incluem Operador, sem o autorizar a iniciar sessão Web.
export type PerfilConta = Perfil | 'Operador';

export interface ContaUtilizador {
  id: Id;
  nome: string;
  email: string;
  perfil: PerfilConta;
  ativo: boolean;
}

export interface DadosUtilizador {
  nome: string;
  email: string;
}

export interface CriarUtilizador extends DadosUtilizador {
  perfil: PerfilConta;
  palavraPasse: string;
}
