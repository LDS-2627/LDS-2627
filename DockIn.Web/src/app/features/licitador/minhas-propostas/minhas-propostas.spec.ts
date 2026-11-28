import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErroApi } from '../../../models/erro-api';
import { MinhaProposta, Participacao } from '../../../models/participacao-licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { MinhasPropostas } from './minhas-propostas';

// Dados sintéticos.
function proposta(dados: Partial<MinhaProposta> = {}): MinhaProposta {
  return {
    id: '310',
    licitacaoId: '12',
    licitadorId: '7',
    valorTotal: '240.5',
    prazoEntregaDias: 15,
    dataSubmissao: '2026-11-20T10:00:00Z',
    selecionada: false,
    ...dados,
  };
}

function participacao(licitacaoId: string): Participacao {
  return {
    licitacaoId,
    artigoId: '5',
    nomeArtigo: 'Caixa arquivo',
    unidade: 'Unidade',
    quantidadePretendida: '20',
    prazoSubmissao: '2026-11-21T18:00:00Z',
    estado: 'Encerrado',
    dataEncerramento: '2026-11-22T09:00:00Z',
    algumaPropostaMinhaSelecionada: true,
  };
}

function pagina(
  itens: MinhaProposta[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<MinhaProposta> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

const NAO_ENCERRADA = new ErroApi(404, 'NAO_ENCONTRADO', 'A participação não existe.');

describe('TC-UT-WEB-LIC-109 — As minhas propostas e resultados (W-LIC-04)', () => {
  let fixture: ComponentFixture<MinhasPropostas>;
  let ecra: HTMLElement;
  let servico: {
    listarMinhasPropostas: ReturnType<typeof vi.fn>;
    obterParticipacao: ReturnType<typeof vi.fn>;
  };

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(MinhasPropostas);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function texto(testid: string): string {
    return ecra.querySelector(`[data-testid="${testid}"]`)?.textContent?.trim() ?? '';
  }

  beforeEach(async () => {
    servico = { listarMinhasPropostas: vi.fn(), obterParticipacao: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [MinhasPropostas],
      providers: [{ provide: ParticipacaoLicitacoesService, useValue: servico }],
    }).compileComponents();
  });

  it('mostra a data, o valor em euros e o prazo de entrega de cada proposta', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(pagina([proposta()]));
    servico.obterParticipacao.mockRejectedValue(NAO_ENCERRADA);

    // Act
    await abrir();

    // Assert
    expect(servico.listarMinhasPropostas).toHaveBeenCalledWith({
      numeroPagina: 1,
      tamanhoPagina: 10,
    });
    const linha = texto('minhas-propostas-linha-310');
    expect(linha).toMatch(/2026-11-20 \d{2}:\d{2}/);
    expect(linha).toContain('€ 240,50');
    expect(linha).toContain('15 dias');
  });

  it('mostra Pendente enquanto a licitação não está encerrada', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(pagina([proposta()]));
    servico.obterParticipacao.mockRejectedValue(NAO_ENCERRADA);

    // Act
    await abrir();

    // Assert
    expect(texto('minhas-propostas-resultado-310')).toBe('Pendente');
  });

  it.each([
    [true, 'Selecionada'],
    [false, 'Não selecionada'],
  ])(
    'mostra o resultado da licitação encerrada (selecionada=%s → %s)',
    async (selecionada, esperado) => {
      // Arrange
      servico.listarMinhasPropostas.mockResolvedValue(pagina([proposta({ selecionada })]));
      servico.obterParticipacao.mockResolvedValue(participacao('12'));

      // Act
      await abrir();

      // Assert
      expect(texto('minhas-propostas-resultado-310')).toBe(esperado);
    },
  );

  it('consulta cada licitação da página uma única vez', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(
      pagina([
        proposta({ id: '1', licitacaoId: '12' }),
        proposta({ id: '2', licitacaoId: '12' }),
        proposta({ id: '3', licitacaoId: '9007199254740993' }),
      ]),
    );
    servico.obterParticipacao.mockRejectedValue(NAO_ENCERRADA);

    // Act
    await abrir();

    // Assert
    expect(servico.obterParticipacao).toHaveBeenCalledTimes(2);
    expect(servico.obterParticipacao).toHaveBeenCalledWith('12');
    expect(servico.obterParticipacao).toHaveBeenCalledWith('9007199254740993');
  });

  it('não mostra dados de outros licitadores nem a coluna Participante', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(pagina([proposta()]));
    servico.obterParticipacao.mockResolvedValue(participacao('12'));

    // Act
    await abrir();

    // Assert
    const cabecalhos = [...ecra.querySelectorAll('th')].map((th) => th.textContent?.trim());
    expect(cabecalhos).toEqual([
      'Licitação',
      'Data',
      'Valor total',
      'Prazo de entrega',
      'Resultado',
    ]);
    expect(ecra.textContent).not.toContain('Participante');
  });

  it('mostra a mensagem de lista vazia sem consultar participações', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(pagina([]));

    // Act
    await abrir();

    // Assert
    expect(texto('minhas-propostas-vazio')).toBe('Ainda não apresentou propostas.');
    expect(servico.obterParticipacao).not.toHaveBeenCalled();
  });

  it('mostra o erro e não mostra resultados quando a consulta da participação falha', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockResolvedValue(pagina([proposta()]));
    servico.obterParticipacao.mockRejectedValue(
      new ErroApi(0, 'SEM_LIGACAO', 'Não foi possível contactar o servidor.'),
    );

    // Act
    await abrir();

    // Assert
    expect(texto('mensagem-erro')).toContain('Não foi possível contactar o servidor.');
    expect(ecra.querySelector('[data-testid="minhas-propostas-tabela"]')).toBeNull();
  });

  it('mostra o erro da API quando a lista de propostas falha', async () => {
    // Arrange
    servico.listarMinhasPropostas.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );

    // Act
    await abrir();

    // Assert
    expect(texto('mensagem-erro')).toContain('Não tem permissão para esta operação.');
    expect(servico.obterParticipacao).not.toHaveBeenCalled();
  });

  it('pede a página seguinte', async () => {
    // Arrange
    servico.listarMinhasPropostas
      .mockResolvedValueOnce(pagina([proposta()], '11', 1))
      .mockResolvedValueOnce(pagina([proposta({ id: '311' })], '11', 2));
    servico.obterParticipacao.mockRejectedValue(NAO_ENCERRADA);
    await abrir();

    // Act
    ecra.querySelector<HTMLButtonElement>('[data-testid="minhas-propostas-seguinte"]')!.click();
    await fixture.whenStable();

    // Assert
    expect(servico.listarMinhasPropostas).toHaveBeenLastCalledWith({
      numeroPagina: 2,
      tamanhoPagina: 10,
    });
    expect(texto('minhas-propostas-paginacao')).toContain('Página 2 de 2');
  });
});
