import { inject } from '@angular/core';
import { Perfil } from '../models/perfil';
import { AuthService } from '../services/auth';

export const ROTA_LOGIN = '/login';

// Página para onde cada perfil é enviado depois de iniciar sessão.
export const ROTA_INICIAL: Record<Perfil, string> = {
  Administrador: '/administrador',
  GestorStock: '/gestor',
  Licitador: '/licitador',
};

// Usada na rota vazia ('/'): com sessão abre a página do perfil, sem sessão abre o login.
export function rotaDeEntrada(): string {
  const utilizador = inject(AuthService).utilizador();
  return utilizador ? ROTA_INICIAL[utilizador.perfil] : ROTA_LOGIN;
}
