import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../models/armazem';
import { ErroApi } from '../../../models/erro-api';
import { Pagina } from '../../../models/tipos-api';
import { ArmazemService } from '../../../services/armazem';
import { Armazens } from './armazens';

function armazem(dados: Partial<Armazem> = {}): Armazem {
  return { id: '1', nome: 'A-01', descricao: null, ativo: true, ...dados };
}

function pagina(itens: Armazem[], total = String(itens.length), numeroPagina = 1): Pagina<Armazem> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-ARM — Armazens (lista W-ADM-03)', () => {
  let fixture: ComponentFixture<Armazens>;
  let ecra: HTMLElement;
  let service: {
    listarArmazens: ReturnType<typeof vi.fn>;
    criarArmazem: ReturnType<typeof vi.fn>;
    atualizarArmazem: ReturnType<typeof vi.fn>;
  };

  async function abrir(primeiraPagina = pagina([armazem()])): Promise<void> {
    service.listarArmazens.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Armazens);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function clicar(seletor: string): Promise<void> {
    ecra.querySelector<HTMLElement>(seletor)!.click();
    await fixture.whenStable();
  }

  async function escolherEstado(valor: string): Promise<void> {
    const caixa = ecra.querySelector<HTMLSelectElement>('[data-testid="armazens-estado"]')!;
    caixa.value = valor;
    caixa.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = { listarArmazens: vi.fn(), criarArmazem: vi.fn(), atualizarArmazem: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Armazens],
      providers: [{ provide: ArmazemService, useValue: service }],
    }).compileComponents();
  });

  it('mostra o título do ecrã W-ADM-03', async () => {
    // Act
    await abrir();

    // Assert
    expect(ecra.querySelector('h2')?.textContent).toContain('Armazéns e localizações');
  });

  it('abre com a primeira página, sem filtros', async () => {
    // Act
    await abrir();

    // Assert
    expect(service.listarArmazens).toHaveBeenCalledWith({ numeroPagina: 1, tamanhoPagina: 10 });
  });

  it('identifica um armazém inativo e mantém-no na lista', async () => {
    // Arrange + Act
    await abrir(pagina([armazem({ id: '1', ativo: true }), armazem({ id: '2', ativo: false })]));

    // Assert
    const inativo = ecra.querySelector('[data-testid="armazem-2"]')!;
    expect(inativo.querySelector('[data-testid="armazem-estado"]')?.textContent).toContain(
      'Inativo',
    );
    expect(inativo.classList).toContain('armazem-inativo');
    expect(ecra.querySelector('[data-testid="armazem-1"]')?.textContent).toContain('Ativo');
  });

  it('mostra um traço quando o armazém não tem descrição', async () => {
    // Act
    await abrir(pagina([armazem({ descricao: null })]));

    // Assert
    expect(ecra.querySelector('[data-testid="armazem-1"]')?.textContent).toContain('—');
  });

  it.each([
    ['ativos', true],
    ['inativos', false],
  ])('consulta com o filtro de estado %s', async (valor, ativo) => {
    // Arrange
    await abrir();
    await escolherEstado(valor);

    // Act
    await clicar('[data-testid="armazens-consultar"]');

    // Assert
    expect(service.listarArmazens).toHaveBeenLastCalledWith(
      expect.objectContaining({ numeroPagina: 1, ativo }),
    );
  });

  it('mostra a mensagem de lista vazia', async () => {
    // Act
    await abrir(pagina([]));

    // Assert
    expect(ecra.querySelector('[data-testid="armazens-sem-resultados"]')).not.toBeNull();
    expect(ecra.querySelector('[data-testid="armazens-tabela"]')).toBeNull();
  });

  it('passa para a página seguinte mantendo os filtros da última consulta', async () => {
    // Arrange
    await abrir(pagina([armazem()], '25'));
    await escolherEstado('inativos');
    await clicar('[data-testid="armazens-consultar"]');
    await escolherEstado('ativos');

    // Act
    await clicar('[data-testid="armazens-pagina-seguinte"]');

    // Assert
    expect(service.listarArmazens).toHaveBeenLastCalledWith(
      expect.objectContaining({ numeroPagina: 2, ativo: false }),
    );
  });

  it('abre o formulário de criação e bloqueia outra abertura', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('[data-testid="armazens-criar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-armazem-titulo"]')?.textContent).toContain(
      'Criar armazém',
    );
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-criar"]')!.disabled).toBe(
      true,
    );
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazem-editar"]')!.disabled).toBe(
      true,
    );
  });

  it('abre o formulário de edição com o armazém da linha', async () => {
    // Arrange
    await abrir(pagina([armazem({ id: '2', nome: 'A-02' })]));

    // Act
    await clicar('[data-testid="armazem-2"] [data-testid="armazem-editar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-armazem-titulo"]')?.textContent).toContain(
      'Editar armazém',
    );
    expect(
      ecra.querySelector<HTMLInputElement>('[data-testid="formulario-armazem-nome"]')!.value,
    ).toBe('A-02');
  });

  it('depois de criar, fecha o formulário, confirma e volta a consultar', async () => {
    // Arrange
    service.criarArmazem.mockResolvedValue(armazem({ id: '3', nome: 'A-03' }));
    await abrir();
    await clicar('[data-testid="armazens-criar"]');
    const nome = ecra.querySelector<HTMLInputElement>('[data-testid="formulario-armazem-nome"]')!;
    nome.value = 'A-03';
    nome.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    // Act
    await clicar('[data-testid="formulario-armazem-guardar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-armazem"]')).toBeNull();
    expect(ecra.querySelector('[data-testid="armazens-sucesso"]')?.textContent).toContain(
      'Armazém A-03 criado.',
    );
    expect(service.listarArmazens).toHaveBeenCalledTimes(2);
  });

  it('fecha o formulário ao cancelar, sem mensagem de sucesso', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="armazens-criar"]');

    // Act
    await clicar('[data-testid="formulario-armazem-cancelar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-armazem"]')).toBeNull();
    expect(ecra.querySelector('[data-testid="armazens-sucesso"]')).toBeNull();
  });

  it('mostra o erro da API sem tabela', async () => {
    // Arrange
    service.listarArmazens.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );
    fixture = TestBed.createComponent(Armazens);
    ecra = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(ecra.textContent).toContain('Não tem permissão para esta operação.');
    expect(ecra.querySelector('[data-testid="armazens-tabela"]')).toBeNull();
  });
});
