import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { Armazem } from '../models/armazem';
import { ApiClient } from './api-client';
import { ArmazemService } from './armazem';

describe('TC-UT-WEB-ARM-001 — ArmazemService', () => {
  const armazem: Armazem = { id: '9007199254740993', nome: 'A-01', descricao: null, ativo: true };
  let api: {
    get: ReturnType<typeof vi.fn>;
    post: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
  };
  let armazens: ArmazemService;

  beforeEach(() => {
    api = {
      get: vi.fn().mockReturnValue(of(armazem)),
      post: vi.fn().mockReturnValue(of(armazem)),
      put: vi.fn().mockReturnValue(of(armazem)),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    armazens = TestBed.inject(ArmazemService);
  });

  it('lista armazéns só com a paginação quando não há filtros', async () => {
    // Act
    await armazens.listarArmazens({ numeroPagina: 1, tamanhoPagina: 30 });

    // Assert
    expect(api.get).toHaveBeenCalledWith('armazens', { numeroPagina: 1, tamanhoPagina: 30 });
  });

  it('lista armazéns com a pesquisa sem espaços nas pontas e o estado pedido', async () => {
    // Act
    await armazens.listarArmazens({
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: '  Norte ',
      ativo: false,
    });

    // Assert
    expect(api.get).toHaveBeenCalledWith('armazens', {
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: 'Norte',
      ativo: false,
    });
  });

  it('não envia a pesquisa quando só tem espaços', async () => {
    // Act
    await armazens.listarArmazens({ numeroPagina: 1, tamanhoPagina: 30, pesquisa: '   ' });

    // Assert
    expect(api.get).toHaveBeenCalledWith('armazens', { numeroPagina: 1, tamanhoPagina: 30 });
  });

  it('obtém um armazém pelo ID em texto, sem perder precisão', async () => {
    // Act
    const resultado = await armazens.obterArmazem('9007199254740993');

    // Assert
    expect(api.get).toHaveBeenCalledWith('armazens/9007199254740993');
    expect(resultado.id).toBe('9007199254740993');
  });

  it('cria um armazém com o nome e a descrição', async () => {
    // Act
    await armazens.criarArmazem({ nome: 'A-01', descricao: 'Armazém principal' });

    // Assert
    expect(api.post).toHaveBeenCalledWith('armazens', {
      nome: 'A-01',
      descricao: 'Armazém principal',
    });
  });

  it('atualiza o nome e a descrição de um armazém', async () => {
    // Act
    await armazens.atualizarArmazem('7', { nome: 'A-02', descricao: null });

    // Assert
    expect(api.put).toHaveBeenCalledWith('armazens/7', { nome: 'A-02', descricao: null });
  });

  it.each([false, true])('altera o estado do armazém para ativo = %s', async (ativo) => {
    // Act
    await armazens.alterarEstadoArmazem('7', ativo);

    // Assert
    expect(api.put).toHaveBeenCalledWith('armazens/7/estado', { ativo });
  });

  it('propaga o ErroApi devolvido pela API', async () => {
    // Arrange
    const erro = new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.');
    api.get.mockReturnValue(throwError(() => erro));

    // Act + Assert
    await expect(armazens.listarArmazens({ numeroPagina: 1, tamanhoPagina: 30 })).rejects.toBe(
      erro,
    );
  });
});
