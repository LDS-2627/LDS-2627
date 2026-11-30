import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { LicitacoesService } from './licitacoes';

describe('TC-UT-WEB-LIC-001 — Contratos HTTP do Gestor', () => {
  const api = { get: vi.fn(), post: vi.fn() };
  let service: LicitacoesService;
  beforeEach(() => {
    api.get.mockReturnValue(of({}));
    api.post.mockReturnValue(of({}));
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    service = TestBed.inject(LicitacoesService);
  });
  it('cria um único artigo sem armazém e sem converter IDs ou quantidades', async () => {
    // Arrange
    const pedido = {
      artigoId: '9007199254740993',
      quantidadePretendida: '999999999999999.001',
      prazoSubmissao: '2030-01-01T12:00:00.000Z',
    };
    // Act
    await service.criar(pedido);
    // Assert
    expect(api.post).toHaveBeenCalledWith('licitacoes', pedido);
  });
  it('consulta pelo ID sem perda de precisão', async () => {
    // Arrange
    const id = '9007199254740993';
    // Act
    await service.consultar(id);
    // Assert
    expect(api.get).toHaveBeenCalledWith(`licitacoes/${id}`);
  });
  it.each([1, 2])(
    'pede a página %s das licitações abertas no endpoint próprio do Gestor',
    async (numeroPagina) => {
      // Arrange
      api.get.mockReturnValue(of({ itens: [], total: '0', numeroPagina, tamanhoPagina: 10 }));
      // Act
      await service.abertas(numeroPagina);
      // Assert
      expect(api.get).toHaveBeenCalledWith('licitacoes/abertas', {
        numeroPagina,
        tamanhoPagina: 10,
      });
    },
  );
  it('pede a página seguinte de todas as propostas recebidas', async () => {
    // Arrange
    const id = '42';
    // Act
    await service.propostas(id, 2);
    // Assert
    expect(api.get).toHaveBeenCalledWith('licitacoes/42/propostas', {
      numeroPagina: 2,
      tamanhoPagina: 10,
    });
  });
  it.each([null, '9007199254740993'])('encerra com a seleção %s', async (propostaSelecionadaId) => {
    // Arrange
    const pedido = { justificacao: 'Decisão fundamentada', propostaSelecionadaId };
    // Act
    await service.encerrar('42', pedido);
    // Assert
    expect(api.post).toHaveBeenCalledWith('licitacoes/42/encerramento', pedido);
  });
  it('conserva a recusa da API para apresentação ao utilizador', async () => {
    // Arrange
    const erro = new ErroApi(409, 'LICITACAO_ENCERRADA', 'Licitação já encerrada.');
    api.post.mockReturnValue(throwError(() => erro));
    // Act
    const pedido = service.encerrar('42', { justificacao: 'Motivo', propostaSelecionadaId: null });
    // Assert
    await expect(pedido).rejects.toBe(erro);
  });
});
