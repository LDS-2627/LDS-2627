import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErroApi } from '../../../models/erro-api';
import { ExistenciaPesquisa, LocalizacaoExistencias } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { StockService } from '../../../services/stockService';
import { Existencias } from './existencias';

function existencia(dados: Partial<ExistenciaPesquisa> = {}): ExistenciaPesquisa {
  return {
    artigoId: '1',
    nomeArtigo: 'Caixa arquivo',
    unidade: 'Unidade',
    loteId: '12',
    referenciaLote: 'L-26-01',
    validade: null,
    armazemId: '3',
    localizacaoId: '7',
    codigoLocalizacao: 'Corredor 1',
    quantidade: '48',
    ...dados,
  };
}

function pagina(
  itens: ExistenciaPesquisa[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<ExistenciaPesquisa> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

function localizacao(dados: Partial<LocalizacaoExistencias> = {}): LocalizacaoExistencias {
  return {
    localizacaoId: '7',
    armazemId: '3',
    codigo: 'Corredor 1',
    ativa: true,
    temRegistos: true,
    temStock: true,
    existencias: [],
    ...dados,
  };
}

describe('Existencias', () => {
  let component: Existencias;
  let fixture: ComponentFixture<Existencias>;
  let ecra: HTMLElement;
  let stock: {
    pesquisarExistencias: ReturnType<typeof vi.fn>;
    consultarLocalizacao: ReturnType<typeof vi.fn>;
  };

  async function abrir(primeiraPagina = pagina([existencia()])): Promise<void> {
    stock.pesquisarExistencias.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Existencias);
    component = fixture.componentInstance;
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function clicar(seletor: string): Promise<void> {
    ecra.querySelector<HTMLElement>(seletor)!.click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    stock = { pesquisarExistencias: vi.fn(), consultarLocalizacao: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Existencias],
      providers: [{ provide: StockService, useValue: stock }],
    }).compileComponents();
  });

  it('should create', async () => {
    await abrir();
    expect(component).toBeTruthy();
  });

  it('abre com a primeira página de existências, sem filtros', async () => {
    await abrir();

    expect(stock.pesquisarExistencias).toHaveBeenCalledWith(1, 10, '');
    const linha = ecra.querySelector('#tabela-existencias tbody tr')!.textContent!;
    expect(linha).toContain('Caixa arquivo');
    expect(linha).toContain('L-26-01');
    expect(linha).toContain('Corredor 1');
    expect(linha).toContain('48 Unidade');
  });

  it('pesquisa com o texto sem espaços nas pontas e sem mudar maiúsculas', async () => {
    await abrir();
    const caixa = ecra.querySelector<HTMLInputElement>('#pesquisa')!;
    caixa.value = '  CaIxA ';
    caixa.dispatchEvent(new Event('input'));

    await clicar('#consultar');

    expect(stock.pesquisarExistencias).toHaveBeenLastCalledWith(1, 10, 'CaIxA');
  });

  it('distingue pesquisa sem resultados de erro', async () => {
    await abrir(pagina([]));

    expect(ecra.querySelector('#sem-resultados')).not.toBeNull();
    expect(ecra.querySelector('.alert-danger')).toBeNull();
  });

  it('assinala a existência com quantidade zero', async () => {
    await abrir(pagina([existencia({ quantidade: '0.000', unidade: 'Quilograma' })]));

    expect(ecra.querySelector('#tabela-existencias')!.textContent).toContain('quantidade zero');
  });

  it('pagina pela API e desativa os botões nos limites', async () => {
    await abrir(pagina([existencia()], '15'));

    expect(ecra.querySelector('#estado-pagina')!.textContent).toContain('Página 1 de 2');
    expect(ecra.querySelector<HTMLButtonElement>('#pagina-anterior')!.disabled).toBe(true);

    stock.pesquisarExistencias.mockResolvedValue(pagina([existencia()], '15', 2));
    await clicar('#pagina-seguinte');

    expect(stock.pesquisarExistencias).toHaveBeenLastCalledWith(2, 10, '');
    expect(ecra.querySelector('#estado-pagina')!.textContent).toContain('Página 2 de 2');
    expect(ecra.querySelector<HTMLButtonElement>('#pagina-seguinte')!.disabled).toBe(true);
  });

  it('mostra a mensagem de erro devolvida pela API', async () => {
    stock.pesquisarExistencias.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'A pesquisa de inventário exige GestorStock na Web.'),
    );
    fixture = TestBed.createComponent(Existencias);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    expect(ecra.querySelector('.alert-danger')!.textContent).toContain(
      'A pesquisa de inventário exige GestorStock na Web.',
    );
    expect(ecra.querySelector('#tabela-existencias')).toBeNull();
  });

  it('abre a localização com existências', async () => {
    await abrir();
    stock.consultarLocalizacao.mockResolvedValue(
      localizacao({
        existencias: [
          {
            nomeArtigo: 'Caixa arquivo',
            unidade: 'Unidade',
            referenciaLote: 'L-26-01',
            validade: null,
            expirado: false,
            quantidade: '48',
          },
        ],
      }),
    );

    await clicar('#tabela-existencias button.localizacao');

    expect(stock.consultarLocalizacao).toHaveBeenCalledWith('7');
    expect(ecra.querySelector('#tabela-localizacao')!.textContent).toContain('48 Unidade');
    expect(ecra.querySelector('#tabela-existencias')).toBeNull();
  });

  it('distingue localização sem registos', async () => {
    await abrir();
    stock.consultarLocalizacao.mockResolvedValue(
      localizacao({ temRegistos: false, temStock: false, ativa: false }),
    );

    await clicar('#tabela-existencias button.localizacao');

    expect(ecra.querySelector('#sem-registos')).not.toBeNull();
    expect(ecra.querySelector('#so-quantidade-zero')).toBeNull();
    expect(ecra.querySelector('#localizacao-inativa')).not.toBeNull();
  });

  it('distingue localização com registos todos a zero', async () => {
    await abrir();
    stock.consultarLocalizacao.mockResolvedValue(
      localizacao({
        temStock: false,
        existencias: [
          {
            nomeArtigo: 'Caixa arquivo',
            unidade: 'Unidade',
            referenciaLote: 'L-26-01',
            validade: null,
            expirado: false,
            quantidade: '0',
          },
        ],
      }),
    );

    await clicar('#tabela-existencias button.localizacao');

    expect(ecra.querySelector('#so-quantidade-zero')).not.toBeNull();
    expect(ecra.querySelector('#sem-registos')).toBeNull();
    expect(ecra.querySelector('#tabela-localizacao')!.textContent).toContain('quantidade zero');
  });

  it('volta da localização à pesquisa', async () => {
    await abrir();
    stock.consultarLocalizacao.mockResolvedValue(localizacao({ temRegistos: false }));
    await clicar('#tabela-existencias button.localizacao');

    await clicar('#voltar-pesquisa');

    expect(ecra.querySelector('#detalhe-localizacao')).toBeNull();
    expect(ecra.querySelector('#tabela-existencias')).not.toBeNull();
  });
});
