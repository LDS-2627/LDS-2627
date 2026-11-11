import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { StockService } from './stockService';

describe('StockService', () => {
  let api: { get: ReturnType<typeof vi.fn> };
  let stock: StockService;

  beforeEach(() => {
    api = { get: vi.fn().mockReturnValue(of({})) };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    stock = TestBed.inject(StockService);
  });

  it('pesquisa existências com a paginação e o texto tal como foi escrito', async () => {
    await stock.pesquisarExistencias(2, 30, 'ArTiGo');

    // A API ignora maiúsculas/minúsculas; o frontend não altera o termo.
    expect(api.get).toHaveBeenCalledWith('inventario/stock', {
      numeroPagina: 2,
      tamanhoPagina: 30,
      pesquisa: 'ArTiGo',
    });
  });

  it('pesquisa artigos com a paginação e o texto tal como foi escrito', async () => {
    await stock.pesquisarArtigos(1, 10, 'CaIxA');

    expect(api.get).toHaveBeenCalledWith('inventario/artigos', {
      numeroPagina: 1,
      tamanhoPagina: 10,
      pesquisa: 'CaIxA',
    });
  });

  it('consulta as existências de uma localização', async () => {
    await stock.consultarLocalizacao('7');

    expect(api.get).toHaveBeenCalledWith('localizacoes/7/stock');
  });

  it('propaga o ErroApi devolvido pela API', async () => {
    const erro = new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.');
    api.get.mockReturnValue(throwError(() => erro));

    await expect(stock.pesquisarExistencias(1, 30, '')).rejects.toBe(erro);
  });
});
