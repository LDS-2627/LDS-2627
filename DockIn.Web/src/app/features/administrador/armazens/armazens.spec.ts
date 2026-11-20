import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../models/armazem';
import { ErroApi } from '../../../models/erro-api';
import { Pagina } from '../../../models/tipos-api';
import { ArmazemService } from '../../../services/armazem';
import { LigacaoService } from '../../../services/ligacao';
import { LocalizacaoService } from '../../../services/localizacao';
import { Armazens } from './armazens';

function armazem(dados: Partial<Armazem> = {}): Armazem {
  return { id: '1', nome: 'A-01', descricao: null, ativo: true, ...dados };
}

function pagina(itens: Armazem[], total = String(itens.length), numeroPagina = 1): Pagina<Armazem> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-ARM-002 — Armazens (lista W-ADM-03)', () => {
  let fixture: ComponentFixture<Armazens>;
  let ecra: HTMLElement;
  let service: {
    listarArmazens: ReturnType<typeof vi.fn>;
    criarArmazem: ReturnType<typeof vi.fn>;
    atualizarArmazem: ReturnType<typeof vi.fn>;
    alterarEstadoArmazem: ReturnType<typeof vi.fn>;
  };
  let localizacoes: { listarLocalizacoes: ReturnType<typeof vi.fn> };
  let ligacoes: { listarLigacoes: ReturnType<typeof vi.fn> };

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
    service = {
      listarArmazens: vi.fn(),
      criarArmazem: vi.fn(),
      atualizarArmazem: vi.fn(),
      alterarEstadoArmazem: vi.fn(),
    };
    localizacoes = {
      listarLocalizacoes: vi.fn().mockResolvedValue({
        itens: [],
        numeroPagina: 1,
        tamanhoPagina: 10,
        total: '0',
      }),
    };
    ligacoes = {
      listarLigacoes: vi.fn().mockResolvedValue({
        itens: [],
        numeroPagina: 1,
        tamanhoPagina: 100,
        total: '0',
      }),
    };

    await TestBed.configureTestingModule({
      imports: [Armazens],
      providers: [
        { provide: ArmazemService, useValue: service },
        { provide: LocalizacaoService, useValue: localizacoes },
        { provide: LigacaoService, useValue: ligacoes },
      ],
    }).compileComponents();
  });

  it('abre as ligações do armazém da linha e bloqueia as outras ações', async () => {
    // Arrange
    await abrir(pagina([armazem({ id: '9007199254740993', nome: 'A-02' })]));

    // Act
    await clicar('[data-testid="armazem-ligacoes"]');

    // Assert
    expect(ecra.querySelector('[data-testid="ligacoes-titulo"]')?.textContent).toContain(
      'Ligações do armazém A-02',
    );
    expect(ligacoes.listarLigacoes).toHaveBeenCalledWith(
      expect.objectContaining({ armazemId: '9007199254740993' }),
    );
    expect(
      ecra.querySelector<HTMLButtonElement>('[data-testid="armazem-localizacoes"]')!.disabled,
    ).toBe(true);
  });

  it('fecha as ligações e volta a permitir as outras ações', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="armazem-ligacoes"]');

    // Act
    await clicar('[data-testid="ligacoes-fechar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="ligacoes"]')).toBeNull();
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-criar"]')!.disabled).toBe(
      false,
    );
  });

  it('abre as localizações do armazém da linha e bloqueia as outras ações', async () => {
    // Arrange
    await abrir(pagina([armazem({ id: '9007199254740993', nome: 'A-02' })]));

    // Act
    await clicar('[data-testid="armazem-localizacoes"]');

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes-titulo"]')?.textContent).toContain(
      'Localizações do armazém A-02',
    );
    expect(localizacoes.listarLocalizacoes).toHaveBeenCalledWith(
      expect.objectContaining({ armazemId: '9007199254740993' }),
    );
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-criar"]')!.disabled).toBe(
      true,
    );
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazem-editar"]')!.disabled).toBe(
      true,
    );
  });

  it('fecha as localizações e volta a permitir as outras ações', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="armazem-localizacoes"]');

    // Act
    await clicar('[data-testid="localizacoes-fechar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes"]')).toBeNull();
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-criar"]')!.disabled).toBe(
      false,
    );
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

  it.each([
    ['Inativar', true],
    ['Reativar', false],
  ])('mostra "%s" conforme o estado do armazém', async (acao, ativo) => {
    // Act
    await abrir(pagina([armazem({ ativo })]));

    // Assert
    expect(
      ecra.querySelector('[data-testid="armazem-1"] [data-testid="armazem-alterar-estado"]')
        ?.textContent,
    ).toContain(acao);
  });

  it('pede confirmação antes de inativar e não chama a API', async () => {
    // Arrange
    await abrir(pagina([armazem({ nome: 'A-01', ativo: true })]));

    // Act
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Assert
    const confirmacao = ecra.querySelector('[data-testid="armazens-confirmar-estado"]')!;
    expect(confirmacao.textContent).toContain('Inativar o armazém A-01?');
    expect(confirmacao.textContent).toContain('não são apagados');
    expect(service.alterarEstadoArmazem).not.toHaveBeenCalled();
    expect(ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-criar"]')!.disabled).toBe(
      true,
    );
  });

  it('cancelar a confirmação fecha-a sem alterar o estado', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    await clicar('[data-testid="armazens-cancelar-estado"]');

    // Assert
    expect(ecra.querySelector('[data-testid="armazens-confirmar-estado"]')).toBeNull();
    expect(service.alterarEstadoArmazem).not.toHaveBeenCalled();
  });

  it('inativa depois de confirmar, mantém o armazém na lista e volta a consultar', async () => {
    // Arrange
    service.alterarEstadoArmazem.mockResolvedValue(
      armazem({ id: '9007199254740993', ativo: false }),
    );
    await abrir(pagina([armazem({ id: '9007199254740993', ativo: true })]));
    service.listarArmazens.mockResolvedValue(
      pagina([armazem({ id: '9007199254740993', ativo: false })]),
    );
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    await clicar('[data-testid="armazens-confirmar"]');

    // Assert
    expect(service.alterarEstadoArmazem).toHaveBeenCalledWith('9007199254740993', false);
    expect(ecra.querySelector('[data-testid="armazens-sucesso"]')?.textContent).toContain(
      'Armazém A-01 inativado.',
    );
    expect(ecra.querySelector('[data-testid="armazens-confirmar-estado"]')).toBeNull();
    expect(service.listarArmazens).toHaveBeenCalledTimes(2);
    const linha = ecra.querySelector('[data-testid="armazem-9007199254740993"]')!;
    expect(linha.querySelector('[data-testid="armazem-estado"]')?.textContent).toContain('Inativo');
  });

  it('reativa um armazém inativo depois de confirmar', async () => {
    // Arrange
    service.alterarEstadoArmazem.mockResolvedValue(armazem({ ativo: true }));
    await abrir(pagina([armazem({ ativo: false })]));
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    await clicar('[data-testid="armazens-confirmar"]');

    // Assert
    expect(service.alterarEstadoArmazem).toHaveBeenCalledWith('1', true);
    expect(ecra.querySelector('[data-testid="armazens-sucesso"]')?.textContent).toContain(
      'Armazém A-01 reativado.',
    );
  });

  it('inativar o único armazém da última página com o filtro Ativos volta à última página que existe', async () => {
    // Arrange — página 3 de 3, com 21 armazéns ativos
    service.alterarEstadoArmazem.mockResolvedValue(armazem({ id: '21', ativo: false }));
    await abrir(pagina([armazem({ id: '21' })], '21', 3));
    await escolherEstado('ativos');
    await clicar('[data-testid="armazens-consultar"]');
    const dez = Array.from({ length: 10 }, (_, i) => armazem({ id: String(11 + i) }));
    service.listarArmazens
      .mockResolvedValueOnce(pagina([], '20', 3))
      .mockResolvedValueOnce(pagina(dez, '20', 2));
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    await clicar('[data-testid="armazens-confirmar"]');

    // Assert
    expect(service.listarArmazens).toHaveBeenNthCalledWith(
      3,
      expect.objectContaining({ numeroPagina: 3, ativo: true }),
    );
    expect(service.listarArmazens).toHaveBeenLastCalledWith(
      expect.objectContaining({ numeroPagina: 2, ativo: true }),
    );
    expect(ecra.querySelector('[data-testid="armazens-sem-resultados"]')).toBeNull();
    expect(ecra.querySelector('[data-testid="armazens-estado-pagina"]')?.textContent).toContain(
      'Página 2 de 2 (20 registos)',
    );
    expect(
      ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-pagina-anterior"]')!.disabled,
    ).toBe(false);
  });

  it('sem armazéns depois de inativar, mostra a mensagem de lista vazia', async () => {
    // Arrange — o único armazém ativo, na página 1
    service.alterarEstadoArmazem.mockResolvedValue(armazem({ ativo: false }));
    await abrir();
    service.listarArmazens.mockResolvedValue(pagina([], '0'));
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    await clicar('[data-testid="armazens-confirmar"]');

    // Assert
    expect(service.listarArmazens).toHaveBeenCalledTimes(2);
    expect(ecra.querySelector('[data-testid="armazens-sem-resultados"]')).not.toBeNull();
  });

  it('desativa a confirmação enquanto espera pela API', async () => {
    // Arrange
    service.alterarEstadoArmazem.mockReturnValue(new Promise(() => undefined));
    await abrir();
    await clicar('[data-testid="armazem-alterar-estado"]');

    // Act
    ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-confirmar"]')!.click();
    fixture.detectChanges();

    // Assert
    const confirmar = ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-confirmar"]')!;
    expect(confirmar.disabled).toBe(true);
    expect(confirmar.textContent).toContain('A guardar…');
    expect(
      ecra.querySelector<HTMLButtonElement>('[data-testid="armazens-cancelar-estado"]')!.disabled,
    ).toBe(true);
  });

  it.each([
    [403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'],
    [404, 'NAO_ENCONTRADO', 'O armazém indicado não foi encontrado.'],
  ])(
    'com erro %i mantém a confirmação aberta e mostra a mensagem',
    async (status, codigo, mensagem) => {
      // Arrange
      service.alterarEstadoArmazem.mockRejectedValue(new ErroApi(status, codigo, mensagem));
      await abrir();
      await clicar('[data-testid="armazem-alterar-estado"]');

      // Act
      await clicar('[data-testid="armazens-confirmar"]');

      // Assert
      const confirmacao = ecra.querySelector('[data-testid="armazens-confirmar-estado"]')!;
      expect(confirmacao.textContent).toContain(mensagem);
      expect(ecra.querySelector('[data-testid="armazens-sucesso"]')).toBeNull();
      expect(service.listarArmazens).toHaveBeenCalledTimes(1);
    },
  );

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
