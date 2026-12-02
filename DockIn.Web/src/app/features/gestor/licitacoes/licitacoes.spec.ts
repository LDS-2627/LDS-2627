import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ErroApi } from '../../../models/erro-api';
import { LicitacoesService } from '../../../services/licitacoes';
import { StockService } from '../../../services/stockService';
import { Licitacoes } from './licitacoes';

describe('TC-UT-WEB-LIC-004 — Formulário e consulta por ID', () => {
  let fixture: ComponentFixture<Licitacoes>;
  const ativo = { id: '2', nome: 'Artigo', unidade: 'Litro', ativo: true };
  let stock: { pesquisarArtigos: ReturnType<typeof vi.fn> };
  let service: { criar: ReturnType<typeof vi.fn>; abertas: ReturnType<typeof vi.fn> };
  let navegar: ReturnType<typeof vi.spyOn>;
  function elemento<T extends HTMLElement = HTMLElement>(id: string): T {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(`[data-testid="${id}"]`)!;
  }
  async function clicar(id: string): Promise<void> {
    elemento(id).click();
    await fixture.whenStable();
  }
  async function escrever(id: string, valor: string): Promise<void> {
    const input = elemento<HTMLInputElement>(id);
    input.value = valor;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  async function preparar(): Promise<void> {
    await clicar('licitacao-pesquisar');
    await clicar('licitacao-selecionar-artigo');
    await escrever('licitacao-quantidade', '1.125');
    await escrever('licitacao-prazo', '2099-01-01T12:00');
  }
  beforeEach(async () => {
    stock = {
      pesquisarArtigos: vi
        .fn()
        .mockResolvedValue({ itens: [ativo], total: '1', numeroPagina: 1, tamanhoPagina: 10 }),
    };
    service = {
      criar: vi.fn().mockResolvedValue({ id: '9007199254740993' }),
      abertas: vi.fn().mockResolvedValue({ itens: [], total: '0', numeroPagina: 1, tamanhoPagina: 10 }),
    };
    await TestBed.configureTestingModule({
      imports: [Licitacoes],
      providers: [
        provideRouter([]),
        { provide: StockService, useValue: stock },
        { provide: LicitacoesService, useValue: service },
      ],
    }).compileComponents();
    navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(Licitacoes);
    await fixture.whenStable();
  });
  it('consulta o ID introduzido sem conversão numérica', async () => {
    // Arrange
    await escrever('licitacao-id', '9007199254740993');
    // Act
    await clicar('licitacao-consultar');
    // Assert
    expect(navegar).toHaveBeenCalledWith(['/gestor/licitacoes', '9007199254740993']);
  });
  it('não permite selecionar artigos inativos', async () => {
    // Arrange
    stock.pesquisarArtigos.mockResolvedValue({
      itens: [{ ...ativo, ativo: false }],
      total: '1',
      numeroPagina: 1,
      tamanhoPagina: 10,
    });
    // Act
    await clicar('licitacao-pesquisar');
    // Assert
    expect(elemento<HTMLButtonElement>('licitacao-selecionar-artigo').disabled).toBe(true);
  });
  it('cria e abre o detalhe retornado pela API', async () => {
    // Arrange
    await preparar();
    // Act
    await clicar('licitacao-criar');
    // Assert
    expect(service.criar).toHaveBeenCalledWith({
      artigoId: '2',
      quantidadePretendida: '1.125',
      prazoSubmissao: new Date('2099-01-01T12:00').toISOString(),
    });
    expect(navegar).toHaveBeenCalledWith(['/gestor/licitacoes', '9007199254740993']);
  });
  it('mantém o formulário e apresenta a recusa de criação', async () => {
    // Arrange
    await preparar();
    service.criar.mockRejectedValue(new ErroApi(400, 'PEDIDO_INVALIDO', 'O artigo está inativo.'));
    // Act
    await clicar('licitacao-criar');
    // Assert
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('O artigo está inativo.');
    expect(navegar).not.toHaveBeenCalled();
    expect(elemento<HTMLInputElement>('licitacao-quantidade').value).toBe('1.125');
  });
  it('impede pedidos duplicados enquanto a criação está em curso', async () => {
    // Arrange
    await preparar();
    service.criar.mockReturnValue(new Promise(() => {}));
    // Act — duplo clique na mesma submissão
    elemento('licitacao-criar').click();
    elemento('licitacao-criar').click();
    fixture.detectChanges();
    // Assert
    expect(service.criar).toHaveBeenCalledTimes(1);
    expect(elemento('licitacao-criar').closest('fieldset')?.disabled).toBe(true);
  });
});
