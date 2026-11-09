import { inject } from '@angular/core';
import { CanActivateFn } from '@angular/router';
import { Perfil } from '../models/perfil';
import { AuthService } from '../services/auth';

// Só orienta a navegação: a autorização a sério é feita pelo backend.
export const perfilGuard: CanActivateFn = (route) => {
  const perfil = inject(AuthService).utilizador()?.perfil;
  const perfis = (route.data['perfis'] ?? []) as Perfil[];

  return perfil !== undefined && perfis.includes(perfil);
};
