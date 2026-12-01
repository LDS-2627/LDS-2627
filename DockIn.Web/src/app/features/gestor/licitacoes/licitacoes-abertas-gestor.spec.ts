import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ErroApi } from '../../../models/erro-api';
import { Licitacao } from '../../../models/licitacoes';
import { Pagina } from '../../../models/tipos-api';
import { LicitacoesService } from '../../../services/licitacoes';
import { LicitacoesAbertasGestor } from './licitacoes-abertas-gestor';

describe('TC-UT-WEB-LIC-111 — Licitações abertas do Gestor de Stock', () => {
  let fixture: ComponentFixture<LicitacoesAbertasGestor>;
  let service: { abertas: ReturnType<typeof vi.fn> };

  const aberta: Licitacao = {
    id: '9007199254740993',
    artigoId: '5',
    nomeArtigo: 'Óleo',
    unidade: 'Litro',
    quantidadePretendida: '2.500',
    criadaPorId: '7',
    dataCriacao: '2026-11-01T12:00:00Z',
    prazoSubmissao: '2026-12-01T12:00:00Z',
    estado: 'Aberto',
    encerradaPorId: null,
    dataEncerramento: null,
    justificacaoEncerramento: null,
    propostaSelecionadaId: null,
  };

  function pagina(itens: Licitacao[], numeroPagina: number, total: string): Pagina<Licitacao> {
    return { itens, numeroPagina, tamanhoPagina: 10, total };
  }

  function elemento<T extends HTMLElement = HTMLElement>(id: string): T | null {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(`[data-testid="${id}"]`);
  }

  async function criar(): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [LicitacoesAbertasGestor],
      providers: [provideRouter([]), { provide: LicitacoesService, useValue: service }],
    }).compileComponents();
    fixture = TestBed.createComponent(LicitacoesAbertasGestor);
    await fixture.whenStable();
  }

  beforeEach(() => {
    service = { abertas: vi.fn() };
  });

  it('carrega a primeira página e mostra cada licitação com ligação para o detalhe', async () => {
    // Arrange
    service.abertas.mockResolvedValue(pagina([aberta], 1, '1'));
    // Act
    await criar();
    // Assert
    expect(service.abertas).toHaveBeenCalledWith(1);
    expect(elemento(`gestor-abertas-linha-${aberta.id}`)?.textContent).toContain('Óleo');
    expect(elemento(`gestor-abertas-abrir-${aberta.id}`)?.getAttribute('href')).toBe(
      `/gestor/licitacoes/${aberta.id}`,
    );
  });

  it('indica que não há licitações abertas quando a página vem vazia', async () => {
    // Arrange
    service.abertas.mockResolvedValue(pagina([], 1, '0'));
    // Act
    await criar();
    // Assert
    expect(elemento('gestor-abertas-vazio')).not.toBeNull();
    expect(elemento('gestor-abertas-tabela')).toBeNull();
  });

  it('pede a página seguinte quando há mais registos do que cabem na página', async () => {
    // Arrange
    service.abertas.mockResolvedValue(pagina([aberta], 1, '11'));
    await criar();
    // Act
    elemento<HTMLButtonElement>('gestor-abertas-seguinte')!.click();
    await fixture.whenStable();
    // Assert
    expect(service.abertas).toHaveBeenLastCalledWith(2);
  });

  it.each([
    ['10', true],
    ['11', false],
  ])('com %s registos, o botão Seguinte na página 1 fica desativado = %s', async (total, desativado) => {
    // Arrange
    service.abertas.mockResolvedValue(pagina([aberta], 1, total));
    // Act
    await criar();
    // Assert
    expect(elemento<HTMLButtonElement>('gestor-abertas-seguinte')!.disabled).toBe(desativado);
  });

  it('mostra a recusa da API e não apresenta dados antigos', async () => {
    // Arrange
    service.abertas.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'A gestão de licitações exige GestorStock na Web.'),
    );
    // Act
    await criar();
    // Assert
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'A gestão de licitações exige GestorStock na Web.',
    );
    expect(elemento('gestor-abertas-tabela')).toBeNull();
  });
});
