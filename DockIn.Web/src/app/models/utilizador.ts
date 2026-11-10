import { Id } from './tipos-api';
import { Perfil } from './perfil';

export interface Utilizador {
  id: Id;
  nome: string;
  email: string;
  perfil: Perfil;
  ativo: boolean;
}
