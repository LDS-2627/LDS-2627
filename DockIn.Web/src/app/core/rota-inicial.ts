import { Perfil } from '../models/perfil';

// Página para onde cada perfil é enviado depois de iniciar sessão.
export const ROTA_INICIAL: Record<Perfil, string> = {
  Administrador: '/administrador',
  GestorStock: '/gestor',
  Licitador: '/licitador',
};
