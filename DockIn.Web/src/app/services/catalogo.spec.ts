import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { DadosArtigo } from '../models/catalogo';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { CatalogoService } from './catalogo';

const DADOS: DadosArtigo = {
  nome: 'Detergente',
  descricao: null,
  unidade: 'Litro',
  requerValidade: true,
  nivelMinimoStock: '5.000',
};

describe('TC-UT-WEB-ART — CatalogoService', () => {
  let api: {
    get: ReturnType<typeof vi.fn>;
    post: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
  };
  let catalogo: CatalogoService;

  beforeEach(() => {
    api = {
      get: vi.fn().mockReturnValue(of({})),
      post: vi.fn().mockReturnValue(of({})),
      put: vi.fn().mockReturnValue(of({})),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    catalogo = TestBed.inject(CatalogoService);
  });

  it('lista os artigos só com a paginação quando não há filtros', async () => {
    // Act
    await catalogo.listarArtigos({ numeroPagina: 1, tamanhoPagina: 10, pesquisa: '   ' });

    // Assert
    expect(api.get).toHaveBeenCalledWith('catalogo/artigos', {
      numeroPagina: 1,
      tamanhoPagina: 10,
    });
  });

  it('lista os artigos com a pesquisa sem espaços nas pontas e o estado', async () => {
    // Act
    await catalogo.listarArtigos({
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: ' DeTeR ',
      ativo: false,
    });

    // Assert
    expect(api.get).toHaveBeenCalledWith('catalogo/artigos', {
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: 'DeTeR',
      ativo: false,
    });
  });

  it('cria o artigo com os dados indicados', async () => {
    // Act
    await catalogo.criarArtigo(DADOS);

    // Assert
    expect(api.post).toHaveBeenCalledWith('catalogo/artigos', DADOS);
  });

  it('atualiza o artigo pelo seu ID', async () => {
    // Act
    await catalogo.atualizarArtigo('9007199254740993', DADOS);

    // Assert
    expect(api.put).toHaveBeenCalledWith('catalogo/artigos/9007199254740993', DADOS);
  });

  it.each([true, false])('altera o estado do artigo para ativo = %s', async (ativo) => {
    // Act
    await catalogo.alterarEstadoArtigo('7', ativo);

    // Assert
    expect(api.put).toHaveBeenCalledWith('catalogo/artigos/7/estado', { ativo });
  });

  it('propaga o ErroApi devolvido pela API', async () => {
    // Arrange
    const erro = new ErroApi(409, 'UNIDADE_EM_USO', 'A unidade está em uso.');
    api.put.mockReturnValue(throwError(() => erro));

    // Act
    const pedido = catalogo.atualizarArtigo('7', DADOS);

    // Assert
    await expect(pedido).rejects.toBe(erro);
  });
});
