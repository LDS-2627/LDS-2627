import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AlertasService } from './alertas';
import { Config } from './config';

describe('AlertasService', () => {
  let http: HttpTestingController;
  let service: AlertasService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    vi.spyOn(TestBed.inject(Config), 'apiBaseUrl', 'get').mockReturnValue('/api');
    http = TestBed.inject(HttpTestingController);
    service = TestBed.inject(AlertasService);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('TC-UT-WEB-STK-001 — consulta as validades com a paginação e o texto tal como foi escrito', async () => {
    // Arrange
    const pagina = { itens: [], numeroPagina: 2, tamanhoPagina: 10, total: '0' };

    // Act
    const resposta = service.consultarValidades(2, 10, 'LoTe');

    // Assert
    const pedido = http.expectOne((p) => p.url.endsWith('/alertas/validade'));
    pedido.flush(pagina);
    expect(pedido.request.method).toBe('GET');
    expect(pedido.request.params.toString()).toBe('numeroPagina=2&tamanhoPagina=10&pesquisa=LoTe');
    expect(await resposta).toEqual(pagina);
  });

  it('TC-UT-WEB-STK-002 — consulta o stock baixo com a paginação e o texto tal como foi escrito', async () => {
    // Arrange
    const pagina = { itens: [], numeroPagina: 1, tamanhoPagina: 10, total: '0' };

    // Act
    const resposta = service.consultarStockBaixo(1, 10, 'CaIxA');

    // Assert
    const pedido = http.expectOne((p) => p.url.endsWith('/alertas/stock-baixo'));
    pedido.flush(pagina);
    expect(pedido.request.method).toBe('GET');
    expect(pedido.request.params.toString()).toBe('numeroPagina=1&tamanhoPagina=10&pesquisa=CaIxA');
    expect(await resposta).toEqual(pagina);
  });

  it.each([401, 403, 500])(
    'TC-UT-WEB-STK-003 — propaga como ErroApi uma resposta %i',
    async (status) => {
      // Arrange
      const problema = { codigo: 'ERRO', mensagem: 'Falhou.' };

      // Act
      const resposta = service.consultarValidades(1, 10, '');

      // Assert
      http
        .expectOne((p) => p.url.endsWith('/alertas/validade'))
        .flush(problema, { status, statusText: 'Erro' });
      await expect(resposta).rejects.toMatchObject({ name: 'ErroApi', status });
    },
  );
});
