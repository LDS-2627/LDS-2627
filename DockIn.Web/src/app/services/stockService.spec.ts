import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { StockService } from './stockService';
import { AlocacaoStock, PedidoAlocacao } from '../models/alocacaoStock';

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

describe('TC-UT-WEB-STK-003 — StockService.alocar', () => {
  // ID acima de 2^53: um number já não o representa e passaria a apontar para outro lote.
  const pedido: PedidoAlocacao = {
    loteId: '9007199254740993',
    localizacaoOrigemId: '10',
    localizacaoDestinoId: '11',
    quantidade: '5',
  };
  let api: { post: ReturnType<typeof vi.fn> };
  let stock: StockService;

  beforeEach(() => {
    api = { post: vi.fn() };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    stock = TestBed.inject(StockService);
  });

  it('envia o POST com o pedido exato e devolve as quantidades respondidas pela API', async () => {
    // Arrange
    const resposta: AlocacaoStock = {
      loteId: '9007199254740993',
      origem: { localizacaoId: '10', quantidade: '25', versao: '4' },
      destino: { localizacaoId: '11', quantidade: '5', versao: '1' },
    };
    api.post.mockReturnValue(of(resposta));

    // Act
    const resultado = await stock.alocar(pedido);

    // Assert
    expect(api.post).toHaveBeenCalledWith('inventario/alocacoes', pedido);
    expect(resultado).toEqual(resposta);
  });

  it.each<[number, string]>([
    [409, 'VERSAO_STOCK_DIVERGENTE'],
    [422, 'ENTIDADE_IMPROCESSAVEL'],
    [404, 'NAO_ENCONTRADO'],
  ])('propaga a recusa %i (%s) sem a alterar', async (status, codigo) => {
    // Arrange
    const erro = new ErroApi(status, codigo, 'Recusado pela API.');
    api.post.mockReturnValue(throwError(() => erro));

    // Act
    const alocacao = stock.alocar(pedido);

    // Assert
    await expect(alocacao).rejects.toBe(erro);
  });
});
