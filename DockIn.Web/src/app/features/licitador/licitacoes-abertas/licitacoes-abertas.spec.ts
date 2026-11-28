import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ErroApi } from '../../../models/erro-api';
import { LicitacaoAberta } from '../../../models/participacao-licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { LicitacoesAbertas } from './licitacoes-abertas';

// Dados sintéticos.
function licitacao(dados: Partial<LicitacaoAberta> = {}): LicitacaoAberta {
  return {
    id: '12',
    artigoId: '5',
    nomeArtigo: 'Caixa arquivo',
    unidade: 'Unidade',
    quantidadePretendida: '20.000',
    prazoSubmissao: '2026-12-10T18:00:00Z',
    estado: 'Aberto',
    ...dados,
  };
}

function pagina(
  itens: LicitacaoAberta[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<LicitacaoAberta> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-LIC-102 — Licitações abertas (W-LIC-01)', () => {
  let fixture: ComponentFixture<LicitacoesAbertas>;
  let ecra: HTMLElement;
  let servico: { listarAbertas: ReturnType<typeof vi.fn> };

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(LicitacoesAbertas);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function texto(seletor: string): string {
    return ecra.querySelector(seletor)?.textContent?.trim() ?? '';
  }

  beforeEach(async () => {
    servico = { listarAbertas: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [LicitacoesAbertas],
      providers: [provideRouter([]), { provide: ParticipacaoLicitacoesService, useValue: servico }],
    }).compileComponents();
  });

  it('liga cada licitação ao respetivo detalhe', async () => {
    // Arrange
    servico.listarAbertas.mockResolvedValue(pagina([licitacao({ id: '9007199254740993' })]));

    // Act
    await abrir();

    // Assert
    const link = ecra.querySelector<HTMLAnchorElement>(
      '[data-testid="licitacoes-abertas-abrir-9007199254740993"]',
    );
    expect(link?.getAttribute('href')).toBe('/licitador/licitacoes/9007199254740993');
    expect(link?.textContent?.trim()).toBe('Abrir detalhe');
  });

  it('pede a primeira página com 10 licitações ao abrir o ecrã', async () => {
    // Arrange
    servico.listarAbertas.mockResolvedValue(pagina([licitacao()]));

    // Act
    await abrir();

    // Assert
    expect(servico.listarAbertas).toHaveBeenCalledWith({ numeroPagina: 1, tamanhoPagina: 10 });
  });

  it('mostra o artigo, a quantidade sem casas nulas e o prazo de cada licitação aberta', async () => {
    // Arrange
    servico.listarAbertas.mockResolvedValue(pagina([licitacao()]));

    // Act
    await abrir();

    // Assert
    const linha = texto('[data-testid="licitacoes-abertas-linha-12"]');
    expect(linha).toContain('Caixa arquivo');
    expect(linha).toContain('20 Unidade');
    expect(linha).toMatch(/2026-12-10 \d{2}:\d{2}/);
  });

  it('mostra o ID de 64 bits tal como vem da API', async () => {
    // Arrange
    servico.listarAbertas.mockResolvedValue(pagina([licitacao({ id: '9007199254740993' })]));

    // Act
    await abrir();

    // Assert
    expect(texto('[data-testid="licitacoes-abertas-linha-9007199254740993"]')).toContain(
      '9007199254740993',
    );
  });

  it('mostra a mensagem de lista vazia quando não há licitações abertas', async () => {
    // Arrange
    servico.listarAbertas.mockResolvedValue(pagina([]));

    // Act
    await abrir();

    // Assert
    expect(texto('[data-testid="licitacoes-abertas-vazio"]')).toBe('Não há licitações abertas.');
    expect(ecra.querySelector('[data-testid="licitacoes-abertas-tabela"]')).toBeNull();
  });

  it('mostra o erro da API e não mostra a tabela quando a consulta falha', async () => {
    // Arrange
    servico.listarAbertas.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );

    // Act
    await abrir();

    // Assert
    expect(ecra.textContent).toContain('Não tem permissão para esta operação.');
    expect(ecra.querySelector('[data-testid="licitacoes-abertas-tabela"]')).toBeNull();
  });

  it('pede a página seguinte e desativa o botão na última página', async () => {
    // Arrange
    servico.listarAbertas
      .mockResolvedValueOnce(pagina([licitacao()], '11', 1))
      .mockResolvedValueOnce(pagina([licitacao({ id: '13' })], '11', 2));
    await abrir();

    // Act
    ecra.querySelector<HTMLButtonElement>('[data-testid="licitacoes-abertas-seguinte"]')!.click();
    await fixture.whenStable();

    // Assert
    expect(servico.listarAbertas).toHaveBeenLastCalledWith({ numeroPagina: 2, tamanhoPagina: 10 });
    expect(texto('[data-testid="licitacoes-abertas-paginacao"]')).toContain('Página 2 de 2');
    expect(
      ecra.querySelector<HTMLButtonElement>('[data-testid="licitacoes-abertas-seguinte"]')!
        .disabled,
    ).toBe(true);
  });
});
