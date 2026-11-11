import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErroApi } from '../../../models/erro-api';
import { Artigo } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { StockService } from '../../../services/stockService';
import { Artigos } from './artigos';

function artigo(dados: Partial<Artigo> = {}): Artigo {
  return {
    id: '1',
    nome: 'Caixa arquivo',
    descricao: null,
    unidade: 'Unidade',
    requerValidade: false,
    nivelMinimoStock: '20',
    ativo: true,
    ...dados,
  };
}

function pagina(itens: Artigo[], total = String(itens.length), numeroPagina = 1): Pagina<Artigo> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('Artigos', () => {
  let component: Artigos;
  let fixture: ComponentFixture<Artigos>;
  let ecra: HTMLElement;
  let stock: { pesquisarArtigos: ReturnType<typeof vi.fn> };

  async function abrir(primeiraPagina = pagina([artigo()])): Promise<void> {
    stock.pesquisarArtigos.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Artigos);
    component = fixture.componentInstance;
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function clicar(seletor: string): Promise<void> {
    ecra.querySelector<HTMLElement>(seletor)!.click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    stock = { pesquisarArtigos: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Artigos],
      providers: [{ provide: StockService, useValue: stock }],
    }).compileComponents();
  });

  it('should create', async () => {
    await abrir();
    expect(component).toBeTruthy();
  });

  it('abre com a primeira página de artigos, sem pesquisa', async () => {
    await abrir(pagina([artigo({ descricao: 'Cartão A4', requerValidade: true, ativo: false })]));

    expect(stock.pesquisarArtigos).toHaveBeenCalledWith(1, 10, '');
    const linha = ecra.querySelector('#tabela-artigos tbody tr')!.textContent!;
    expect(linha).toContain('Caixa arquivo');
    expect(linha).toContain('Cartão A4');
    expect(linha).toContain('Unidade');
    expect(linha).toContain('20');
    expect(linha).toContain('Exige');
    expect(linha).toContain('inativo');
  });

  it('pesquisa com o texto sem espaços nas pontas e sem mudar maiúsculas', async () => {
    await abrir();
    const caixa = ecra.querySelector<HTMLInputElement>('#pesquisa')!;
    caixa.value = '  CaIxA ';
    caixa.dispatchEvent(new Event('input'));

    await clicar('#consultar');

    expect(stock.pesquisarArtigos).toHaveBeenLastCalledWith(1, 10, 'CaIxA');
  });

  it('distingue pesquisa sem resultados de erro', async () => {
    await abrir(pagina([]));

    expect(ecra.querySelector('#sem-resultados')).not.toBeNull();
    expect(ecra.querySelector('.alert-danger')).toBeNull();
  });

  it('pagina pela API e desativa os botões nos limites', async () => {
    await abrir(pagina([artigo()], '15'));

    expect(ecra.querySelector('#estado-pagina')!.textContent).toContain('Página 1 de 2');
    expect(ecra.querySelector<HTMLButtonElement>('#pagina-anterior')!.disabled).toBe(true);

    stock.pesquisarArtigos.mockResolvedValue(pagina([artigo()], '15', 2));
    await clicar('#pagina-seguinte');

    expect(stock.pesquisarArtigos).toHaveBeenLastCalledWith(2, 10, '');
    expect(ecra.querySelector('#estado-pagina')!.textContent).toContain('Página 2 de 2');
    expect(ecra.querySelector<HTMLButtonElement>('#pagina-seguinte')!.disabled).toBe(true);
  });

  it('mostra a mensagem de erro devolvida pela API', async () => {
    stock.pesquisarArtigos.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'A pesquisa de inventário exige GestorStock na Web.'),
    );
    fixture = TestBed.createComponent(Artigos);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    expect(ecra.querySelector('.alert-danger')!.textContent).toContain(
      'A pesquisa de inventário exige GestorStock na Web.',
    );
    expect(ecra.querySelector('#tabela-artigos')).toBeNull();
  });
});
