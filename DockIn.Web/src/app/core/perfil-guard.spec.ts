import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { Perfil } from '../models/perfil';
import { AuthService } from '../services/auth';
import { perfilGuard } from './perfil-guard';

function executar(perfilAtual: Perfil | null, perfisDaRota: Perfil[]): unknown {
  const utilizador = perfilAtual
    ? { id: '1', nome: 'X', email: 'x@dockin.local', perfil: perfilAtual, ativo: true }
    : null;

  TestBed.configureTestingModule({
    providers: [{ provide: AuthService, useValue: { utilizador: signal(utilizador) } }],
  });

  const rota = { data: { perfis: perfisDaRota } } as unknown as ActivatedRouteSnapshot;
  return TestBed.runInInjectionContext(() => perfilGuard(rota, {} as RouterStateSnapshot));
}

describe('perfilGuard', () => {
  it('deixa entrar o perfil autorizado na rota', () => {
    expect(executar('GestorStock', ['GestorStock'])).toBe(true);
  });

  it('envia outro perfil para a sua página inicial', () => {
    expect(String(executar('Licitador', ['Administrador']))).toBe('/licitador');
  });

  // TC-UT-WEB-ARM: só o Administrador entra na gestão de armazéns (I060).
  it('deixa o Administrador entrar na área de administração', () => {
    expect(executar('Administrador', ['Administrador'])).toBe(true);
  });

  it.each([
    ['GestorStock', '/gestor'],
    ['Licitador', '/licitador'],
  ] as const)(
    'envia o %s para a sua página inicial na área de administração',
    (perfil, destino) => {
      expect(String(executar(perfil, ['Administrador']))).toBe(destino);
    },
  );

  it('envia para o login quando não há utilizador autenticado', () => {
    expect(String(executar(null, ['Administrador']))).toBe('/login');
  });
});
