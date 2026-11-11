import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { RespostaSessao } from '../models/sessao';
import { ApiClient } from './api-client';
import { AuthService } from './auth';

const AGORA = Date.parse('2026-11-09T10:00:00Z');

function resposta(expiraEm = '2026-11-09T11:00:00Z'): RespostaSessao {
  return {
    accessToken: 'token-1',
    tokenType: 'Bearer',
    expiraEm,
    utilizador: {
      id: '7',
      nome: 'Gestor',
      email: 'gestor@dockin.local',
      perfil: 'GestorStock',
      ativo: true,
    },
  };
}

describe('AuthService', () => {
  let api: { post: ReturnType<typeof vi.fn>; delete: ReturnType<typeof vi.fn> };
  let auth: AuthService;

  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(AGORA);
    api = { post: vi.fn(), delete: vi.fn() };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function entrar(dados = resposta()): Promise<void> {
    api.post.mockReturnValue(of(dados));
    await auth.iniciarSessao('gestor@dockin.local', 'Segredo!1');
  }

  it('começa sem sessão', () => {
    expect(auth.autenticado()).toBe(false);
    expect(auth.utilizador()).toBeNull();
    expect(auth.accessToken).toBeNull();
  });

  it('iniciarSessao envia a plataforma Web e guarda o token e o utilizador', async () => {
    await entrar();

    expect(api.post).toHaveBeenCalledWith('auth/sessoes', {
      email: 'gestor@dockin.local',
      palavraPasse: 'Segredo!1',
      plataforma: 'Web',
    });
    expect(auth.autenticado()).toBe(true);
    expect(auth.utilizador()?.perfil).toBe('GestorStock');
    expect(auth.accessToken).toBe('token-1');
  });

  it('iniciarSessao com credenciais recusadas não cria sessão e devolve o erro', async () => {
    const erro = new ErroApi(401, 'NAO_AUTENTICADO', 'Credenciais inválidas.');
    api.post.mockReturnValue(throwError(() => erro));

    await expect(auth.iniciarSessao('x@dockin.local', 'errada')).rejects.toBe(erro);
    expect(auth.autenticado()).toBe(false);
    expect(auth.accessToken).toBeNull();
  });

  it('termina a sessão quando expiraEm é atingido', async () => {
    await entrar(resposta('2026-11-09T10:30:00Z'));

    vi.advanceTimersByTime(30 * 60 * 1000 - 1);
    expect(auth.autenticado()).toBe(true);

    vi.advanceTimersByTime(1);
    expect(auth.autenticado()).toBe(false);
    expect(auth.accessToken).toBeNull();
    expect(auth.motivoFimSessao()).toBe('expirada');
  });

  it('não aceita uma sessão que já chegou expirada', async () => {
    await entrar(resposta('2026-11-09T09:59:59Z'));

    expect(auth.autenticado()).toBe(false);
    expect(auth.motivoFimSessao()).toBe('expirada');
  });

  it('terminarSessao pede ao servidor a revogação e limpa a sessão', async () => {
    await entrar();
    api.delete.mockReturnValue(of(undefined));

    await auth.terminarSessao();

    expect(api.delete).toHaveBeenCalledWith('auth/sessao');
    expect(auth.autenticado()).toBe(false);
    expect(auth.accessToken).toBeNull();
    expect(auth.motivoFimSessao()).toBe('logout');
  });

  it('terminarSessao limpa a sessão local mesmo se o servidor falhar', async () => {
    await entrar();
    const erro = new ErroApi(0, 'SEM_LIGACAO', 'Não foi possível contactar o servidor.');
    api.delete.mockReturnValue(throwError(() => erro));

    await expect(auth.terminarSessao()).rejects.toBe(erro);
    expect(auth.autenticado()).toBe(false);
  });

  it('terminarSessao sem sessão não contacta o servidor', async () => {
    await auth.terminarSessao();

    expect(api.delete).not.toHaveBeenCalled();
  });

  it('terminarSessaoLocal regista o motivo e cancela a expiração agendada', async () => {
    await entrar();

    auth.terminarSessaoLocal('revogada');
    vi.advanceTimersByTime(60 * 60 * 1000);

    expect(auth.autenticado()).toBe(false);
    expect(auth.motivoFimSessao()).toBe('revogada');
  });

  it('terminarSessaoLocal sem sessão não altera o motivo', () => {
    auth.terminarSessaoLocal('revogada');

    expect(auth.motivoFimSessao()).toBeNull();
  });

  it('novo login limpa o motivo do fim da sessão anterior', async () => {
    await entrar();
    auth.terminarSessaoLocal('revogada');

    await entrar();

    expect(auth.motivoFimSessao()).toBeNull();
    expect(auth.autenticado()).toBe(true);
  });
});
