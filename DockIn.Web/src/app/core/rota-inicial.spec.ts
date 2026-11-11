import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Perfil } from '../models/perfil';
import { AuthService } from '../services/auth';
import { rotaDeEntrada } from './rota-inicial';

function executar(perfil: Perfil | null): string {
  const utilizador = perfil
    ? { id: '1', nome: 'X', email: 'x@dockin.local', perfil, ativo: true }
    : null;

  TestBed.configureTestingModule({
    providers: [{ provide: AuthService, useValue: { utilizador: signal(utilizador) } }],
  });

  return TestBed.runInInjectionContext(() => rotaDeEntrada());
}

describe('rotaDeEntrada', () => {
  it('sem sessão abre o login', () => {
    expect(executar(null)).toBe('/login');
  });

  it('com sessão abre a página inicial do perfil', () => {
    expect(executar('Administrador')).toBe('/administrador');
    TestBed.resetTestingModule();
    expect(executar('GestorStock')).toBe('/gestor');
    TestBed.resetTestingModule();
    expect(executar('Licitador')).toBe('/licitador');
  });
});
