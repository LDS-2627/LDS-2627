import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { Ligacao, parCanonico } from '../models/ligacao';
import { ApiClient } from './api-client';
import { LigacaoService } from './ligacao';

describe('TC-UT-WEB-ARM-005 — parCanonico', () => {
  it('mantém o par que já está por ordem', () => {
    expect(parCanonico('3', '10')).toEqual(['3', '10']);
  });

  it('troca o par quando a origem é maior que o destino', () => {
    expect(parCanonico('10', '3')).toEqual(['3', '10']);
  });

  it('compara IDs de 64 bits sem perder precisão', () => {
    // 9007199254740993 e 9007199254740992 são iguais se convertidos para number.
    expect(parCanonico('9007199254740993', '9007199254740992')).toEqual([
      '9007199254740992',
      '9007199254740993',
    ]);
  });
});

describe('TC-UT-WEB-ARM-006 — LigacaoService', () => {
  const ligacao: Ligacao = { armazemId: '1', localizacaoAId: '3', localizacaoBId: '10' };
  let api: {
    get: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };
  let ligacoes: LigacaoService;

  beforeEach(() => {
    api = {
      get: vi.fn().mockReturnValue(of(ligacao)),
      put: vi.fn().mockReturnValue(of(ligacao)),
      delete: vi.fn().mockReturnValue(of(null)),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    ligacoes = TestBed.inject(LigacaoService);
  });

  it('lista ligações só com a paginação quando não há filtro', async () => {
    // Act
    await ligacoes.listarLigacoes({ numeroPagina: 1, tamanhoPagina: 30 });

    // Assert
    expect(api.get).toHaveBeenCalledWith('ligacoes', { numeroPagina: 1, tamanhoPagina: 30 });
  });

  it('lista as ligações de um armazém', async () => {
    // Act
    await ligacoes.listarLigacoes({
      numeroPagina: 1,
      tamanhoPagina: 30,
      armazemId: '9007199254740993',
    });

    // Assert
    expect(api.get).toHaveBeenCalledWith('ligacoes', {
      numeroPagina: 1,
      tamanhoPagina: 30,
      armazemId: '9007199254740993',
    });
  });

  it.each([
    ['3', '10'],
    ['10', '3'],
  ])('cria a ligação %s–%s com o par pela ordem A < B', async (origem, destino) => {
    // Act
    const resultado = await ligacoes.criarLigacao(origem, destino);

    // Assert
    expect(api.put).toHaveBeenCalledWith('ligacoes/3/10', {});
    expect(resultado).toEqual(ligacao);
  });

  it.each([
    ['3', '10'],
    ['10', '3'],
  ])('remove a ligação %s–%s com o par pela ordem A < B', async (origem, destino) => {
    // Act
    await ligacoes.removerLigacao(origem, destino);

    // Assert
    expect(api.delete).toHaveBeenCalledWith('ligacoes/3/10');
  });

  it('propaga o ErroApi quando a ligação a remover não existe', async () => {
    // Arrange
    const erro = new ErroApi(404, 'NAO_ENCONTRADO', 'Ligação não encontrada.');
    api.delete.mockReturnValue(throwError(() => erro));

    // Act + Assert
    await expect(ligacoes.removerLigacao('3', '10')).rejects.toBe(erro);
  });
});
