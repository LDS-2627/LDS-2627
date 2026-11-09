import { Service, signal } from '@angular/core';
import { Utilizador } from '../models/utilizador';

// Utilizador autenticado, só em memória (modelo de classes do frontend web, secção 2).
// É preenchido pelo login (issue de autenticação).
@Service()
export class AuthService {
  readonly utilizador = signal<Utilizador | null>(null);
}
