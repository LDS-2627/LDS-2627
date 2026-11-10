import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Perfil } from '../models/perfil';
import { AuthService } from '../services/auth';
import { ROTA_INICIAL, ROTA_LOGIN } from './rota-inicial';

// Só orienta a navegação: a autorização a sério é feita pelo backend.
// Sem sessão envia para o login; com um perfil não autorizado envia para a página desse perfil.
export const perfilGuard: CanActivateFn = (route) => {
  const utilizador = inject(AuthService).utilizador();
  const router = inject(Router);
  const perfis = (route.data['perfis'] ?? []) as Perfil[];

  if (!utilizador) {
    return router.parseUrl(ROTA_LOGIN);
  }

  if (perfis.includes(utilizador.perfil)) {
    return true;
  }

  return router.parseUrl(ROTA_INICIAL[utilizador.perfil]);
};
