import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ErroApi } from '../../../models/erro-api';
import { LicitacaoAberta } from '../../../models/participacao-licitacoes';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { RELOGIO } from '../../../shared/relogio';
import { DetalheLicitacaoAberta } from './detalhe-licitacao-aberta';

// Dados sintéticos. O ID 9007199254740993 perde precisão se for convertido para number.
const ID_GRANDE = '9007199254740993';

const licitacao: LicitacaoAberta = {
  id: ID_GRANDE,
  artigoId: '5',
  nomeArtigo: 'Caixa arquivo',
  unidade: 'Unidade',
  quantidadePretendida: '20.000',
  prazoSubmissao: '2026-12-10T18:00:00Z',
  estado: 'Aberto',
};

describe('TC-UT-WEB-LIC-104 — Detalhe da licitação aberta (W-LIC-02)', () => {
  let fixture: ComponentFixture<DetalheLicitacaoAberta>;
  let ecra: HTMLElement;
  let servico: { obterAberta: ReturnType<typeof vi.fn> };
  const relogioOriginal = RELOGIO.agora;

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(DetalheLicitacaoAberta);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function existe(testid: string): boolean {
    return ecra.querySelector(`[data-testid="${testid}"]`) !== null;
  }

  beforeEach(async () => {
    servico = { obterAberta: vi.fn() };
    RELOGIO.agora = () => new Date('2026-12-01T10:00:00Z');
    await TestBed.configureTestingModule({
      imports: [DetalheLicitacaoAberta],
      providers: [
        provideRouter([]),
        { provide: ParticipacaoLicitacoesService, useValue: servico },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: ID_GRANDE }) } },
        },
      ],
    }).compileComponents();
  });

  afterEach(() => {
    RELOGIO.agora = relogioOriginal;
  });

  it('pede a licitação com o ID da rota em texto', async () => {
    // Arrange
    servico.obterAberta.mockResolvedValue(licitacao);

    // Act
    await abrir();

    // Assert
    expect(servico.obterAberta).toHaveBeenCalledWith(ID_GRANDE);
  });

  it('mostra o resumo, o artigo e a quantidade pretendida', async () => {
    // Arrange
    servico.obterAberta.mockResolvedValue(licitacao);

    // Act
    await abrir();

    // Assert
    expect(ecra.querySelector('[data-testid="detalhe-licitacao-resumo"]')?.textContent).toMatch(
      new RegExp(`Licitação ${ID_GRANDE} • Aberto até 2026-12-10 \\d{2}:\\d{2}`),
    );
    const artigo = ecra.querySelector('[data-testid="detalhe-licitacao-artigo"]')?.textContent;
    expect(artigo).toContain('Caixa arquivo');
    expect(artigo).toContain('20 Unidade');
    expect(existe('detalhe-licitacao-prazo-terminado')).toBe(false);
  });

  it('liga ao formulário de proposta enquanto o prazo não terminou', async () => {
    // Arrange
    servico.obterAberta.mockResolvedValue(licitacao);

    // Act
    await abrir();

    // Assert
    const link = ecra.querySelector('[data-testid="detalhe-licitacao-apresentar-proposta"]');
    expect(link?.getAttribute('href')).toBe(`/licitador/licitacoes/${ID_GRANDE}/proposta`);
  });

  it('avisa que o prazo terminou quando a licitação continua aberta depois do prazo', async () => {
    // Arrange
    RELOGIO.agora = () => new Date('2026-12-10T18:00:00Z');
    servico.obterAberta.mockResolvedValue(licitacao);

    // Act
    await abrir();

    // Assert
    expect(existe('detalhe-licitacao-prazo-terminado')).toBe(true);
    expect(existe('detalhe-licitacao-apresentar-proposta')).toBe(false);
  });

  it('informa que a licitação não existe ou foi encerrada quando a API devolve 404', async () => {
    // Arrange
    servico.obterAberta.mockRejectedValue(
      new ErroApi(404, 'NAO_ENCONTRADO', 'A licitação não existe.'),
    );

    // Act
    await abrir();

    // Assert
    expect(existe('detalhe-licitacao-nao-encontrada')).toBe(true);
    expect(existe('detalhe-licitacao-resumo')).toBe(false);
    expect(existe('mensagem-erro')).toBe(false);
  });

  it('mostra o erro da API quando a consulta falha por outro motivo', async () => {
    // Arrange
    servico.obterAberta.mockRejectedValue(
      new ErroApi(0, 'SEM_LIGACAO', 'Não foi possível contactar o servidor.'),
    );

    // Act
    await abrir();

    // Assert
    expect(ecra.querySelector('[data-testid="mensagem-erro"]')?.textContent).toContain(
      'Não foi possível contactar o servidor.',
    );
    expect(existe('detalhe-licitacao-resumo')).toBe(false);
  });
});
