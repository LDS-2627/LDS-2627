import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { LicitacaoAberta, MinhaProposta } from '../models/participacao-licitacoes';
import { Pagina } from '../models/tipos-api';
import { ApiClient } from './api-client';
import { ParticipacaoLicitacoesService } from './participacao-licitacoes';

// Dados sintéticos. O ID 9007199254740993 perde precisão se for convertido para number.
const ID_GRANDE = '9007199254740993';

const licitacao: LicitacaoAberta = {
  id: ID_GRANDE,
  artigoId: '5',
  nomeArtigo: 'Caixa arquivo',
  unidade: 'Unidade',
  quantidadePretendida: '20',
  prazoSubmissao: '2026-12-10T18:00:00Z',
  estado: 'Aberto',
};

const proposta: MinhaProposta = {
  id: '310',
  licitacaoId: ID_GRANDE,
  licitadorId: '7',
  valorTotal: '240.00',
  prazoEntregaDias: 15,
  dataSubmissao: '2026-11-23T10:00:00Z',
  selecionada: false,
};

function pagina<T>(itens: T[]): Pagina<T> {
  return { itens, numeroPagina: 1, tamanhoPagina: 30, total: String(itens.length) };
}

describe('TC-UT-WEB-LIC-101 — ParticipacaoLicitacoesService', () => {
  let api: { get: ReturnType<typeof vi.fn>; post: ReturnType<typeof vi.fn> };
  let servico: ParticipacaoLicitacoesService;

  beforeEach(() => {
    api = { get: vi.fn(), post: vi.fn() };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    servico = TestBed.inject(ParticipacaoLicitacoesService);
  });

  it('consulta as licitações abertas com a paginação pedida', async () => {
    // Arrange
    api.get.mockReturnValue(of(pagina([licitacao])));

    // Act
    const resultado = await servico.listarAbertas({ numeroPagina: 2, tamanhoPagina: 10 });

    // Assert
    expect(api.get).toHaveBeenCalledWith('licitacoes-abertas', {
      numeroPagina: 2,
      tamanhoPagina: 10,
    });
    expect(resultado.itens).toEqual([licitacao]);
  });

  it('obtém a licitação aberta com um ID de 64 bits sem perder precisão', async () => {
    // Arrange
    api.get.mockReturnValue(of(licitacao));

    // Act
    const resultado = await servico.obterAberta(ID_GRANDE);

    // Assert
    expect(api.get).toHaveBeenCalledWith(`licitacoes-abertas/${ID_GRANDE}`);
    expect(resultado.id).toBe(ID_GRANDE);
  });

  it('submete a proposta com o valor em texto e o prazo como número', async () => {
    // Arrange
    api.post.mockReturnValue(of(proposta));

    // Act
    const resultado = await servico.submeterProposta(ID_GRANDE, {
      valorTotal: '240.00',
      prazoEntregaDias: 15,
    });

    // Assert
    expect(api.post).toHaveBeenCalledTimes(1);
    expect(api.post).toHaveBeenCalledWith(`licitacoes/${ID_GRANDE}/propostas`, {
      valorTotal: '240.00',
      prazoEntregaDias: 15,
    });
    expect(resultado).toEqual(proposta);
  });

  it('propaga o 409 da licitação encerrada sem repetir o pedido', async () => {
    // Arrange
    const erro = new ErroApi(409, 'LICITACAO_ENCERRADA', 'A licitação está encerrada.');
    api.post.mockReturnValue(throwError(() => erro));

    // Act + Assert
    await expect(
      servico.submeterProposta('3', { valorTotal: '10.00', prazoEntregaDias: 1 }),
    ).rejects.toBe(erro);
    expect(api.post).toHaveBeenCalledTimes(1);
  });

  it('consulta as propostas do próprio Licitador', async () => {
    // Arrange
    api.get.mockReturnValue(of(pagina([proposta])));

    // Act
    const resultado = await servico.listarMinhasPropostas({ numeroPagina: 1, tamanhoPagina: 30 });

    // Assert
    expect(api.get).toHaveBeenCalledWith('minhas-propostas', {
      numeroPagina: 1,
      tamanhoPagina: 30,
    });
    expect(resultado.itens).toEqual([proposta]);
  });

  it('consulta o histórico de participações do próprio Licitador', async () => {
    // Arrange
    api.get.mockReturnValue(of(pagina([])));

    // Act
    const resultado = await servico.listarMinhasParticipacoes({
      numeroPagina: 1,
      tamanhoPagina: 30,
    });

    // Assert
    expect(api.get).toHaveBeenCalledWith('minhas-participacoes', {
      numeroPagina: 1,
      tamanhoPagina: 30,
    });
    expect(resultado.total).toBe('0');
  });

  it('propaga o 401 da sessão expirada para o interceptor tratar', async () => {
    // Arrange
    const erro = new ErroApi(401, 'SESSAO_INVALIDA', 'A sessão expirou.');
    api.get.mockReturnValue(throwError(() => erro));

    // Act + Assert
    await expect(servico.obterAberta('1')).rejects.toBe(erro);
  });

  it('obtém a participação de uma licitação encerrada pelo ID em texto', async () => {
    // Arrange
    api.get.mockReturnValue(of({ licitacaoId: ID_GRANDE }));

    // Act
    await servico.obterParticipacao(ID_GRANDE);

    // Assert
    expect(api.get).toHaveBeenCalledWith(`minhas-participacoes/${ID_GRANDE}`);
  });
});
