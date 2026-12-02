import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { Localizacao } from '../models/localizacao';
import { ApiClient } from './api-client';
import { LocalizacaoService } from './localizacao';

describe('TC-UT-WEB-ARM-004 — LocalizacaoService', () => {
  const localizacao: Localizacao = {
    localizacaoId: '9007199254740993',
    armazemId: '9007199254740995',
    codigo: 'REC-01',
    tipo: 'Entrada',
    ativo: true,
  };
  let api: {
    get: ReturnType<typeof vi.fn>;
    post: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
  };
  let localizacoes: LocalizacaoService;

  beforeEach(() => {
    api = {
      get: vi.fn().mockReturnValue(of(localizacao)),
      post: vi.fn().mockReturnValue(of(localizacao)),
      put: vi.fn().mockReturnValue(of(localizacao)),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    localizacoes = TestBed.inject(LocalizacaoService);
  });

  it('lista localizações só com a paginação quando não há filtros', async () => {
    // Act
    await localizacoes.listarLocalizacoes({ numeroPagina: 1, tamanhoPagina: 30 });

    // Assert
    expect(api.get).toHaveBeenCalledWith('localizacoes', { numeroPagina: 1, tamanhoPagina: 30 });
  });

  it('lista as localizações de um armazém, com o ID em texto e o filtro "ativa"', async () => {
    // Act
    await localizacoes.listarLocalizacoes({
      numeroPagina: 2,
      tamanhoPagina: 10,
      armazemId: '9007199254740995',
      ativa: false,
    });

    // Assert
    expect(api.get).toHaveBeenCalledWith('localizacoes', {
      numeroPagina: 2,
      tamanhoPagina: 10,
      armazemId: '9007199254740995',
      ativa: false,
    });
  });

  it.each([
    { numeroPagina: 1, tamanhoPagina: 10 },
    { numeroPagina: 2, tamanhoPagina: 10, ativa: true },
  ])(
    'TC-UT-WEB-STK-026 — lista as localizações no endpoint do armazém com %o, sem converter o ID',
    async (filtro) => {
      // Arrange
      const armazemId = '9007199254740995';

      // Act
      await localizacoes.listarDoArmazem(armazemId, filtro);

      // Assert
      expect(api.get).toHaveBeenCalledWith(`armazens/${armazemId}/localizacoes`, filtro);
    },
  );

  it('cria uma localização no armazém indicado', async () => {
    // Act
    const resultado = await localizacoes.criarLocalizacao({
      armazemId: '9007199254740995',
      codigo: 'REC-01',
      tipo: 'Entrada',
    });

    // Assert
    expect(api.post).toHaveBeenCalledWith('localizacoes', {
      armazemId: '9007199254740995',
      codigo: 'REC-01',
      tipo: 'Entrada',
    });
    expect(resultado.localizacaoId).toBe('9007199254740993');
  });

  it('atualiza o código e o tipo de uma localização', async () => {
    // Act
    await localizacoes.atualizarLocalizacao('9007199254740993', {
      codigo: 'REC-02',
      tipo: 'Armazenamento',
    });

    // Assert
    expect(api.put).toHaveBeenCalledWith('localizacoes/9007199254740993', {
      codigo: 'REC-02',
      tipo: 'Armazenamento',
    });
  });

  it.each([false, true])('altera o estado da localização para ativa = %s', async (ativa) => {
    // Act
    await localizacoes.alterarEstadoLocalizacao('7', ativa);

    // Assert
    expect(api.put).toHaveBeenCalledWith('localizacoes/7/estado', { ativa });
  });

  it('propaga o conflito de código repetido devolvido pela API', async () => {
    // Arrange
    const erro = new ErroApi(409, 'REFERENCIA_DUPLICADA', 'O código já existe neste armazém.');
    api.post.mockReturnValue(throwError(() => erro));

    // Act + Assert
    await expect(
      localizacoes.criarLocalizacao({ armazemId: '3', codigo: 'REC-01', tipo: 'Entrada' }),
    ).rejects.toBe(erro);
  });
});
