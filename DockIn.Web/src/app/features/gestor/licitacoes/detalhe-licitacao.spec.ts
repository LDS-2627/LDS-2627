import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { ErroApi } from '../../../models/erro-api';
import { Licitacao, Proposta } from '../../../models/licitacoes';
import { LicitacoesService } from '../../../services/licitacoes';
import { DetalheLicitacao } from './detalhe-licitacao';

const LICITACAO: Licitacao = {
  id: '1',
  artigoId: '2',
  nomeArtigo: 'Artigo',
  unidade: 'Unidade',
  quantidadePretendida: '10.000',
  prazoSubmissao: '2020-01-01T00:00:00Z',
  criadaPorId: '3',
  dataCriacao: '2019-01-01T00:00:00Z',
  estado: 'Aberto',
  encerradaPorId: null,
  dataEncerramento: null,
  justificacaoEncerramento: null,
  propostaSelecionadaId: null,
};
const PROPOSTA: Proposta = {
  id: '9',
  licitacaoId: '1',
  licitadorId: '8',
  valorTotal: '12.50',
  prazoEntregaDias: 3,
  dataSubmissao: '2019-01-02T00:00:00Z',
  selecionada: false,
};
const PAGINA = { itens: [PROPOSTA], numeroPagina: 1, tamanhoPagina: 10, total: '11' };

describe('TC-UT-WEB-LIC-003 — Propostas e encerramento (F017/F018)', () => {
  let fixture: ComponentFixture<DetalheLicitacao>;
  let service: {
    consultar: ReturnType<typeof vi.fn>;
    propostas: ReturnType<typeof vi.fn>;
    encerrar: ReturnType<typeof vi.fn>;
  };
  let parametros: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  function elemento<T extends HTMLElement = HTMLElement>(id: string): T | null {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(`[data-testid="${id}"]`);
  }
  async function clicar(id: string): Promise<void> {
    elemento(id)!.click();
    await fixture.whenStable();
  }
  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(DetalheLicitacao);
    await fixture.whenStable();
  }
  async function motivo(texto: string): Promise<void> {
    const caixa = elemento<HTMLTextAreaElement>('encerramento-justificacao')!;
    caixa.value = texto;
    caixa.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  beforeEach(async () => {
    parametros = new BehaviorSubject(convertToParamMap({ id: '1' }));
    service = {
      consultar: vi.fn().mockResolvedValue(LICITACAO),
      propostas: vi.fn().mockResolvedValue(PAGINA),
      encerrar: vi.fn().mockResolvedValue({
        ...LICITACAO,
        estado: 'Encerrado',
        justificacaoEncerramento: 'Motivo',
      }),
    };
    await TestBed.configureTestingModule({
      imports: [DetalheLicitacao],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { paramMap: parametros } },
        { provide: LicitacoesService, useValue: service },
      ],
    }).compileComponents();
  });
  it('não trata o prazo ultrapassado como encerramento', async () => {
    // Arrange — API devolve Aberto mesmo com prazo passado
    // Act
    await abrir();
    // Assert
    expect(elemento('licitacao-estado')?.textContent).toContain('Aberto');
    expect(elemento('licitacao-encerrar')).not.toBeNull();
  });
  it('consulta a segunda página sem perder a seleção anterior', async () => {
    // Arrange
    await abrir();
    await clicar('proposta-selecionar');
    service.propostas.mockResolvedValue({ ...PAGINA, itens: [], numeroPagina: 2 });
    // Act
    await clicar('propostas-seguinte');
    // Assert
    expect(service.propostas).toHaveBeenLastCalledWith('1', 2);
    expect(elemento('encerramento-selecao')?.textContent).toContain('#9');
  });
  it('exige justificação antes de confirmar', async () => {
    // Arrange
    await abrir();
    await motivo('   ');
    // Act
    await clicar('licitacao-encerrar');
    // Assert
    expect(elemento('encerramento-validacao')?.textContent).toContain('justificação');
    expect(service.encerrar).not.toHaveBeenCalled();
  });
  it('permite cancelar a confirmação sem enviar o pedido', async () => {
    // Arrange
    await abrir();
    await motivo('Motivo');
    await clicar('licitacao-encerrar');
    // Act
    await clicar('encerramento-cancelar');
    // Assert
    expect(elemento('encerramento-confirmacao')).toBeNull();
    expect(service.encerrar).not.toHaveBeenCalled();
  });
  it('encerra sem seleção e remove a ação de encerramento', async () => {
    // Arrange
    await abrir();
    await motivo(' Motivo ');
    await clicar('licitacao-encerrar');
    // Act
    await clicar('encerramento-confirmar');
    // Assert
    expect(service.encerrar).toHaveBeenCalledExactlyOnceWith('1', {
      justificacao: 'Motivo',
      propostaSelecionadaId: null,
    });
    expect(elemento('licitacao-encerrar')).toBeNull();
    expect(elemento('licitacao-sucesso')?.textContent).toContain('encerrada');
  });
  it('envia apenas a proposta selecionada nesta licitação', async () => {
    // Arrange
    await abrir();
    await clicar('proposta-selecionar');
    await motivo('Motivo');
    await clicar('licitacao-encerrar');
    // Act
    await clicar('encerramento-confirmar');
    // Assert
    expect(service.encerrar).toHaveBeenCalledWith('1', {
      justificacao: 'Motivo',
      propostaSelecionadaId: '9',
    });
  });
  it('mostra o conflito sem anunciar sucesso', async () => {
    // Arrange
    service.encerrar.mockRejectedValue(
      new ErroApi(409, 'LICITACAO_ENCERRADA', 'Licitação já encerrada.'),
    );
    await abrir();
    await motivo('Motivo');
    await clicar('licitacao-encerrar');
    // Act
    await clicar('encerramento-confirmar');
    // Assert
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Licitação já encerrada.');
    expect(elemento('licitacao-sucesso')).toBeNull();
  });
  it('não confunde falha ao consultar propostas com uma lista vazia', async () => {
    // Arrange
    service.propostas.mockRejectedValue(
      new ErroApi(0, 'SEM_LIGACAO', 'Não foi possível contactar o servidor.'),
    );
    // Act
    await abrir();
    // Assert
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Repetir consulta das propostas',
    );
    expect(elemento('licitacao-propostas')).toBeNull();
  });
  it('limpa a seleção ao consultar outra licitação', async () => {
    // Arrange
    await abrir();
    await clicar('proposta-selecionar');
    service.consultar.mockResolvedValue({ ...LICITACAO, id: '2' });
    service.propostas.mockResolvedValue({ ...PAGINA, itens: [], total: '0' });
    // Act
    parametros.next(convertToParamMap({ id: '2' }));
    await fixture.whenStable();
    // Assert
    expect(elemento('encerramento-selecao')?.textContent).toContain('Sem seleção');
    expect(elemento('licitacao-numero')?.textContent).toBe('2');
  });
  it('não oferece reabertura de uma licitação encerrada', async () => {
    // Arrange
    service.consultar.mockResolvedValue({
      ...LICITACAO,
      estado: 'Encerrado',
      propostaSelecionadaId: '9',
      justificacaoEncerramento: 'Melhor proposta',
    });
    // Act
    await abrir();
    // Assert
    expect(elemento('licitacao-encerrar')).toBeNull();
    expect(elemento('proposta-selecionar')).toBeNull();
    expect(elemento('licitacao-motivo')?.textContent).toContain('Melhor proposta');
  });
});
