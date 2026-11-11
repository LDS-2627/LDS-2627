import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../services/auth';
import { sessaoInterceptor } from './sessao-interceptor';

describe('sessaoInterceptor', () => {
  let auth: { accessToken: string | null; terminarSessaoLocal: ReturnType<typeof vi.fn> };
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };
  let http: HttpClient;
  let servidor: HttpTestingController;

  beforeEach(() => {
    auth = { accessToken: null, terminarSessaoLocal: vi.fn() };
    router = { navigateByUrl: vi.fn().mockResolvedValue(true) };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([sessaoInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
      ],
    });

    http = TestBed.inject(HttpClient);
    servidor = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    servidor.verify();
  });

  it('sem sessão não acrescenta o cabeçalho Authorization', async () => {
    const resposta = firstValueFrom(http.post('/api/auth/sessoes', {}));

    const pedido = servidor.expectOne('/api/auth/sessoes');
    expect(pedido.request.headers.has('Authorization')).toBe(false);
    pedido.flush({});
    await resposta;
  });

  it('com sessão envia o token como Bearer', async () => {
    auth.accessToken = 'token-1';

    const resposta = firstValueFrom(http.get('/api/auth/me'));

    const pedido = servidor.expectOne('/api/auth/me');
    expect(pedido.request.headers.get('Authorization')).toBe('Bearer token-1');
    pedido.flush({});
    await resposta;
  });

  it('resposta 401 com sessão termina a sessão local e volta ao login', async () => {
    auth.accessToken = 'token-1';

    const resposta = firstValueFrom(http.get('/api/auth/me'));
    servidor.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(resposta).rejects.toMatchObject({ status: 401 });
    expect(auth.terminarSessaoLocal).toHaveBeenCalledWith('revogada');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login');
  });

  it('outros erros não terminam a sessão', async () => {
    auth.accessToken = 'token-1';

    const resposta = firstValueFrom(http.get('/api/produtos'));
    servidor.expectOne('/api/produtos').flush(null, { status: 403, statusText: 'Forbidden' });

    await expect(resposta).rejects.toMatchObject({ status: 403 });
    expect(auth.terminarSessaoLocal).not.toHaveBeenCalled();
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('resposta 401 sem sessão (login recusado) não navega', async () => {
    const resposta = firstValueFrom(http.post('/api/auth/sessoes', {}));
    servidor
      .expectOne('/api/auth/sessoes')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(resposta).rejects.toMatchObject({ status: 401 });
    expect(auth.terminarSessaoLocal).not.toHaveBeenCalled();
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });
});
