import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../../models/armazem';
import { ErroApi } from '../../../../models/erro-api';
import { Localizacao } from '../../../../models/localizacao';
import { Pagina } from '../../../../models/tipos-api';
import { LocalizacaoService } from '../../../../services/localizacao';
import { Localizacoes } from './localizacoes';

const armazem: Armazem = { id: '9007199254740993', nome: 'A-01', descricao: null, ativo: true };

function localizacao(dados: Partial<Localizacao> = {}): Localizacao {
  return {
    localizacaoId: '1',
    armazemId: armazem.id,
    codigo: 'REC-01',
    tipo: 'Entrada',
    ativo: true,
    ...dados,
  };
}

function pagina(
  itens: Localizacao[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<Localizacao> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-ARM-007 — Localizacoes (lista dentro de W-ADM-03)', () => {
  let fixture: ComponentFixture<Localizacoes>;
  let ecra: HTMLElement;
  let service: {
    listarLocalizacoes: ReturnType<typeof vi.fn>;
    criarLocalizacao: ReturnType<typeof vi.fn>;
    atualizarLocalizacao: ReturnType<typeof vi.fn>;
    alterarEstadoLocalizacao: ReturnType<typeof vi.fn>;
  };

  async function abrir(
    primeiraPagina = pagina([localizacao()]),
    doArmazem: Armazem = armazem,
  ): Promise<void> {
    service.listarLocalizacoes.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Localizacoes);
    fixture.componentRef.setInput('armazem', doArmazem);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function botao(seletor: string): HTMLButtonElement {
    return ecra.querySelector<HTMLButtonElement>(seletor)!;
  }

  async function clicar(seletor: string): Promise<void> {
    botao(seletor).click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = {
      listarLocalizacoes: vi.fn(),
      criarLocalizacao: vi.fn(),
      atualizarLocalizacao: vi.fn(),
      alterarEstadoLocalizacao: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [Localizacoes],
      providers: [{ provide: LocalizacaoService, useValue: service }],
    }).compileComponents();
  });

  it('pede a primeira página das localizações do armazém, com o ID em texto', async () => {
    // Act
    await abrir();

    // Assert
    expect(service.listarLocalizacoes).toHaveBeenCalledWith({
      numeroPagina: 1,
      tamanhoPagina: 10,
      armazemId: '9007199254740993',
    });
    expect(ecra.querySelector('[data-testid="localizacoes-titulo"]')?.textContent).toContain(
      'Localizações do armazém A-01',
    );
  });

  it('mostra código, tipo e estado e identifica a localização inativa', async () => {
    // Arrange + Act
    await abrir(
      pagina([
        localizacao({ localizacaoId: '1', codigo: 'REC-01', tipo: 'Entrada', ativo: true }),
        localizacao({ localizacaoId: '2', codigo: 'COR-01', tipo: 'Armazenamento', ativo: false }),
      ]),
    );

    // Assert
    const inativa = ecra.querySelector('[data-testid="localizacao-2"]')!;
    expect(inativa.textContent).toContain('COR-01');
    expect(inativa.textContent).toContain('Armazenamento');
    expect(inativa.querySelector('[data-testid="localizacao-estado"]')?.textContent).toContain(
      'Inativa',
    );
    expect(ecra.querySelector('[data-testid="localizacao-1"]')?.textContent).toContain('Ativa');
  });

  it('mostra a mensagem de armazém sem localizações', async () => {
    // Act
    await abrir(pagina([]));

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes-sem-resultados"]')).not.toBeNull();
    expect(ecra.querySelector('[data-testid="localizacoes-tabela"]')).toBeNull();
  });

  it('passa para a página seguinte do mesmo armazém', async () => {
    // Arrange
    await abrir(pagina([localizacao()], '25'));

    // Act
    ecra.querySelector<HTMLElement>('[data-testid="localizacoes-pagina-seguinte"]')!.click();
    await fixture.whenStable();

    // Assert
    expect(service.listarLocalizacoes).toHaveBeenLastCalledWith({
      numeroPagina: 2,
      tamanhoPagina: 10,
      armazemId: '9007199254740993',
    });
  });

  it('mostra o erro da API sem tabela', async () => {
    // Arrange
    service.listarLocalizacoes.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );
    fixture = TestBed.createComponent(Localizacoes);
    fixture.componentRef.setInput('armazem', armazem);
    ecra = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(ecra.textContent).toContain('Não tem permissão para esta operação.');
    expect(ecra.querySelector('[data-testid="localizacoes-tabela"]')).toBeNull();
  });

  it('abre o formulário de criação e bloqueia as outras ações', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('[data-testid="localizacoes-criar"]');

    // Assert
    expect(
      ecra.querySelector('[data-testid="formulario-localizacao-titulo"]')?.textContent,
    ).toContain('Criar localização');
    expect(botao('[data-testid="localizacoes-criar"]').disabled).toBe(true);
    expect(botao('[data-testid="localizacao-editar"]').disabled).toBe(true);
  });

  it('abre o formulário de edição com a localização da linha', async () => {
    // Arrange
    await abrir(pagina([localizacao({ localizacaoId: '2', codigo: 'COR-01' })]));

    // Act
    await clicar('[data-testid="localizacao-2"] [data-testid="localizacao-editar"]');

    // Assert
    expect(
      ecra.querySelector('[data-testid="formulario-localizacao-titulo"]')?.textContent,
    ).toContain('Editar localização');
    expect(
      ecra.querySelector<HTMLInputElement>('[data-testid="formulario-localizacao-codigo"]')!.value,
    ).toBe('COR-01');
  });

  it('com o armazém inativo, avisa e não deixa criar nem editar', async () => {
    // Act
    await abrir(pagina([localizacao()]), { ...armazem, ativo: false });

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes-armazem-inativo"]')).not.toBeNull();
    expect(botao('[data-testid="localizacoes-criar"]').disabled).toBe(true);
    expect(botao('[data-testid="localizacao-editar"]').disabled).toBe(true);
  });

  it('depois de criar, fecha o formulário, confirma e volta a consultar', async () => {
    // Arrange
    service.criarLocalizacao.mockResolvedValue(localizacao({ codigo: 'SAI-01', tipo: 'Saída' }));
    await abrir();
    await clicar('[data-testid="localizacoes-criar"]');
    const codigo = ecra.querySelector<HTMLInputElement>(
      '[data-testid="formulario-localizacao-codigo"]',
    )!;
    codigo.value = 'SAI-01';
    codigo.dispatchEvent(new Event('input'));
    const tipo = ecra.querySelector<HTMLSelectElement>(
      '[data-testid="formulario-localizacao-tipo"]',
    )!;
    tipo.value = 'Saída';
    tipo.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    // Act
    await clicar('[data-testid="formulario-localizacao-guardar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-localizacao"]')).toBeNull();
    expect(ecra.querySelector('[data-testid="localizacoes-sucesso"]')?.textContent).toContain(
      'Localização SAI-01 criada.',
    );
    expect(service.listarLocalizacoes).toHaveBeenCalledTimes(2);
  });

  it('fecha o formulário ao cancelar, sem mensagem de sucesso', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="localizacoes-criar"]');

    // Act
    await clicar('[data-testid="formulario-localizacao-cancelar"]');

    // Assert
    expect(ecra.querySelector('[data-testid="formulario-localizacao"]')).toBeNull();
    expect(ecra.querySelector('[data-testid="localizacoes-sucesso"]')).toBeNull();
  });

  it.each([
    ['Inativar', true],
    ['Reativar', false],
  ])('mostra "%s" conforme o estado da localização', async (acao, ativo) => {
    // Act
    await abrir(pagina([localizacao({ ativo })]));

    // Assert
    expect(botao('[data-testid="localizacao-alterar-estado"]').textContent).toContain(acao);
  });

  it('pede confirmação antes de inativar e não chama a API', async () => {
    // Arrange
    await abrir(pagina([localizacao({ codigo: 'REC-01', ativo: true })]));

    // Act
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Assert
    const confirmacao = ecra.querySelector('[data-testid="localizacoes-confirmar-estado"]')!;
    expect(confirmacao.textContent).toContain('Inativar a localização REC-01?');
    expect(confirmacao.textContent).toContain('não são');
    expect(service.alterarEstadoLocalizacao).not.toHaveBeenCalled();
    expect(botao('[data-testid="localizacoes-criar"]').disabled).toBe(true);
  });

  it('cancelar a confirmação fecha-a sem alterar o estado', async () => {
    // Arrange
    await abrir();
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Act
    await clicar('[data-testid="localizacoes-cancelar-estado"]');

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes-confirmar-estado"]')).toBeNull();
    expect(service.alterarEstadoLocalizacao).not.toHaveBeenCalled();
  });

  it('inativa depois de confirmar, mantém a localização na lista e volta a consultar', async () => {
    // Arrange
    const id = '9007199254740993';
    service.alterarEstadoLocalizacao.mockResolvedValue(
      localizacao({ localizacaoId: id, ativo: false }),
    );
    await abrir(pagina([localizacao({ localizacaoId: id, ativo: true })]));
    service.listarLocalizacoes.mockResolvedValue(
      pagina([localizacao({ localizacaoId: id, ativo: false })]),
    );
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Act
    await clicar('[data-testid="localizacoes-confirmar"]');

    // Assert
    expect(service.alterarEstadoLocalizacao).toHaveBeenCalledWith(id, false);
    expect(ecra.querySelector('[data-testid="localizacoes-sucesso"]')?.textContent).toContain(
      'Localização REC-01 inativada.',
    );
    expect(ecra.querySelector('[data-testid="localizacoes-confirmar-estado"]')).toBeNull();
    expect(service.listarLocalizacoes).toHaveBeenCalledTimes(2);
    const linha = ecra.querySelector(`[data-testid="localizacao-${id}"]`)!;
    expect(linha.querySelector('[data-testid="localizacao-estado"]')?.textContent).toContain(
      'Inativa',
    );
  });

  it('reativa uma localização inativa depois de confirmar', async () => {
    // Arrange
    service.alterarEstadoLocalizacao.mockResolvedValue(localizacao({ ativo: true }));
    await abrir(pagina([localizacao({ ativo: false })]));
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Act
    await clicar('[data-testid="localizacoes-confirmar"]');

    // Assert
    expect(service.alterarEstadoLocalizacao).toHaveBeenCalledWith('1', true);
    expect(ecra.querySelector('[data-testid="localizacoes-sucesso"]')?.textContent).toContain(
      'Localização REC-01 reativada.',
    );
  });

  it('desativa a confirmação enquanto espera pela API', async () => {
    // Arrange
    service.alterarEstadoLocalizacao.mockReturnValue(new Promise(() => undefined));
    await abrir();
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Act
    botao('[data-testid="localizacoes-confirmar"]').click();
    fixture.detectChanges();

    // Assert
    const confirmar = botao('[data-testid="localizacoes-confirmar"]');
    expect(confirmar.disabled).toBe(true);
    expect(confirmar.textContent).toContain('A guardar…');
    expect(botao('[data-testid="localizacoes-cancelar-estado"]').disabled).toBe(true);
  });

  it('com erro da API mantém a confirmação aberta e mostra a mensagem', async () => {
    // Arrange
    service.alterarEstadoLocalizacao.mockRejectedValue(
      new ErroApi(409, 'RECURSO_INATIVO', 'O armazém está inativo.'),
    );
    await abrir();
    await clicar('[data-testid="localizacao-alterar-estado"]');

    // Act
    await clicar('[data-testid="localizacoes-confirmar"]');

    // Assert
    const confirmacao = ecra.querySelector('[data-testid="localizacoes-confirmar-estado"]')!;
    expect(confirmacao.textContent).toContain('O armazém está inativo.');
    expect(ecra.querySelector('[data-testid="localizacoes-sucesso"]')).toBeNull();
    expect(service.listarLocalizacoes).toHaveBeenCalledTimes(1);
  });

  it('com o armazém inativo, não deixa inativar nem reativar', async () => {
    // Act
    await abrir(pagina([localizacao()]), { ...armazem, ativo: false });

    // Assert
    expect(botao('[data-testid="localizacao-alterar-estado"]').disabled).toBe(true);
  });

  it('avisa quem o abriu quando se carrega em Fechar', async () => {
    // Arrange
    await abrir();
    const fechado = vi.fn();
    fixture.componentInstance.fechado.subscribe(fechado);

    // Act
    ecra.querySelector<HTMLElement>('[data-testid="localizacoes-fechar"]')!.click();

    // Assert
    expect(fechado).toHaveBeenCalledTimes(1);
  });
});
