import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../../models/armazem';
import { ErroApi } from '../../../../models/erro-api';
import { Ligacao } from '../../../../models/ligacao';
import { Localizacao } from '../../../../models/localizacao';
import { Pagina } from '../../../../models/tipos-api';
import { LigacaoService } from '../../../../services/ligacao';
import { LocalizacaoService } from '../../../../services/localizacao';
import { Ligacoes } from './ligacoes';

const armazem: Armazem = { id: '9007199254740995', nome: 'A-01', descricao: null, ativo: true };

function localizacao(localizacaoId: string, codigo: string): Localizacao {
  return { localizacaoId, armazemId: armazem.id, codigo, tipo: 'Entrada', ativo: true };
}

function ligacao(a: string, b: string): Ligacao {
  return { armazemId: armazem.id, localizacaoAId: a, localizacaoBId: b };
}

function pagina<T>(itens: T[], total = String(itens.length)): Pagina<T> {
  return { itens, numeroPagina: 1, tamanhoPagina: 100, total };
}

// IDs de texto: 10 é maior que 3, embora '10' < '3' como texto.
const localizacoes = [
  localizacao('3', 'REC-01'),
  localizacao('10', 'COR-01'),
  localizacao('12', 'SAI-01'),
];

describe('TC-UT-WEB-ARM-009 — Ligacoes (W-ADM-05)', () => {
  let fixture: ComponentFixture<Ligacoes>;
  let ecra: HTMLElement;
  let ligacoesService: {
    listarLigacoes: ReturnType<typeof vi.fn>;
    criarLigacao: ReturnType<typeof vi.fn>;
    removerLigacao: ReturnType<typeof vi.fn>;
  };
  let localizacoesService: { listarLocalizacoes: ReturnType<typeof vi.fn> };

  async function abrir(
    ligacoes: Ligacao[] = [ligacao('3', '10')],
    doArmazem: Armazem = armazem,
  ): Promise<void> {
    ligacoesService.listarLigacoes.mockResolvedValue(pagina(ligacoes));
    fixture = TestBed.createComponent(Ligacoes);
    fixture.componentRef.setInput('armazem', doArmazem);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function elemento<T extends HTMLElement = HTMLButtonElement>(testid: string): T {
    return ecra.querySelector<T>(`[data-testid="${testid}"]`)!;
  }

  async function clicar(testid: string): Promise<void> {
    elemento(testid).click();
    await fixture.whenStable();
  }

  async function escolher(origem: string, destino: string): Promise<void> {
    for (const [testid, valor] of [
      ['ligacoes-origem', origem],
      ['ligacoes-destino', destino],
    ]) {
      const caixa = elemento<HTMLSelectElement>(testid);
      caixa.value = valor;
      caixa.dispatchEvent(new Event('change'));
    }
    await fixture.whenStable();
  }

  beforeEach(async () => {
    ligacoesService = {
      listarLigacoes: vi.fn(),
      criarLigacao: vi.fn(),
      removerLigacao: vi.fn(),
    };
    localizacoesService = {
      listarLocalizacoes: vi.fn().mockResolvedValue(pagina(localizacoes)),
    };

    await TestBed.configureTestingModule({
      imports: [Ligacoes],
      providers: [
        { provide: LigacaoService, useValue: ligacoesService },
        { provide: LocalizacaoService, useValue: localizacoesService },
      ],
    }).compileComponents();
  });

  it('pede as localizações e as ligações do armazém, com o ID em texto', async () => {
    // Act
    await abrir();

    // Assert
    const filtro = { numeroPagina: 1, tamanhoPagina: 100, armazemId: '9007199254740995' };
    expect(localizacoesService.listarLocalizacoes).toHaveBeenCalledWith(filtro);
    expect(ligacoesService.listarLigacoes).toHaveBeenCalledWith(filtro);
    expect(elemento('ligacoes-titulo').textContent).toContain('Ligações do armazém A-01');
  });

  it('mostra cada ligação com os códigos das localizações', async () => {
    // Act
    await abrir([ligacao('3', '10')]);

    // Assert
    const linha = elemento('ligacao-3-10');
    expect(linha.textContent).toContain('REC-01');
    expect(linha.textContent).toContain('COR-01');
  });

  it('oferece como origem e destino as localizações do armazém', async () => {
    // Act
    await abrir();

    // Assert
    const opcoes = Array.from(elemento<HTMLSelectElement>('ligacoes-origem').options)
      .filter((o) => o.value !== '')
      .map((o) => o.textContent?.trim());
    expect(opcoes).toEqual(['REC-01', 'COR-01', 'SAI-01']);
  });

  it('mostra a mensagem de armazém sem ligações', async () => {
    // Act
    await abrir([]);

    // Assert
    expect(elemento('ligacoes-sem-resultados')).not.toBeNull();
    expect(elemento('ligacoes-tabela')).toBeNull();
  });

  it('não deixa guardar sem origem e destino escolhidos', async () => {
    // Act
    await abrir();

    // Assert
    expect(elemento('ligacoes-guardar').disabled).toBe(true);
  });

  it('cria a ligação, confirma e volta a consultar', async () => {
    // Arrange
    ligacoesService.criarLigacao.mockResolvedValue(ligacao('10', '12'));
    await abrir();
    await escolher('12', '10');

    // Act
    await clicar('ligacoes-guardar');

    // Assert
    expect(ligacoesService.criarLigacao).toHaveBeenCalledWith('12', '10');
    expect(elemento('ligacoes-sucesso').textContent).toContain('Ligação COR-01 – SAI-01 criada.');
    expect(ligacoesService.listarLigacoes).toHaveBeenCalledTimes(2);
  });

  it('recusa origem igual ao destino sem chamar a API', async () => {
    // Arrange
    await abrir();
    await escolher('3', '3');

    // Act
    await clicar('ligacoes-guardar');

    // Assert
    expect(elemento('ligacoes-aviso').textContent).toContain('têm de ser localizações diferentes');
    expect(ligacoesService.criarLigacao).not.toHaveBeenCalled();
  });

  it.each([
    ['3', '10'],
    ['10', '3'],
  ])('recusa a ligação repetida %s–%s sem chamar a API', async (origem, destino) => {
    // Arrange
    await abrir([ligacao('3', '10')]);
    await escolher(origem, destino);

    // Act
    await clicar('ligacoes-guardar');

    // Assert
    expect(elemento('ligacoes-aviso').textContent).toContain('Esta ligação já existe.');
    expect(ligacoesService.criarLigacao).not.toHaveBeenCalled();
  });

  it('mostra o erro da API ao criar e não dá a ligação como criada', async () => {
    // Arrange
    ligacoesService.criarLigacao.mockRejectedValue(
      new ErroApi(409, 'RECURSO_INATIVO', 'O armazém está inativo.'),
    );
    await abrir();
    await escolher('3', '12');

    // Act
    await clicar('ligacoes-guardar');

    // Assert
    expect(ecra.textContent).toContain('O armazém está inativo.');
    expect(elemento('ligacoes-sucesso')).toBeNull();
    expect(ligacoesService.listarLigacoes).toHaveBeenCalledTimes(1);
  });

  it('desativa o botão enquanto espera pela API', async () => {
    // Arrange
    ligacoesService.criarLigacao.mockReturnValue(new Promise(() => undefined));
    await abrir();
    await escolher('3', '12');

    // Act
    elemento('ligacoes-guardar').click();
    fixture.detectChanges();

    // Assert
    expect(elemento('ligacoes-guardar').disabled).toBe(true);
    expect(elemento('ligacoes-guardar').textContent).toContain('A guardar…');
  });

  it('pede confirmação antes de remover e não chama a API', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('ligacao-remover');

    // Assert
    expect(elemento('ligacoes-confirmar-remocao').textContent).toContain(
      'Remover a ligação REC-01 – COR-01?',
    );
    expect(ligacoesService.removerLigacao).not.toHaveBeenCalled();
  });

  it('cancelar a remoção fecha a confirmação sem chamar a API', async () => {
    // Arrange
    await abrir();
    await clicar('ligacao-remover');

    // Act
    await clicar('ligacoes-cancelar-remocao');

    // Assert
    expect(elemento('ligacoes-confirmar-remocao')).toBeNull();
    expect(ligacoesService.removerLigacao).not.toHaveBeenCalled();
  });

  it('remove depois de confirmar e volta a consultar', async () => {
    // Arrange
    ligacoesService.removerLigacao.mockResolvedValue(undefined);
    await abrir();
    await clicar('ligacao-remover');
    ligacoesService.listarLigacoes.mockResolvedValue(pagina([]));

    // Act
    await clicar('ligacoes-confirmar');

    // Assert
    expect(ligacoesService.removerLigacao).toHaveBeenCalledWith('3', '10');
    expect(elemento('ligacoes-sucesso').textContent).toContain('Ligação REC-01 – COR-01 removida.');
    expect(elemento('ligacoes-sem-resultados')).not.toBeNull();
  });

  it('com erro da API ao remover, mantém a confirmação aberta com a mensagem', async () => {
    // Arrange
    ligacoesService.removerLigacao.mockRejectedValue(
      new ErroApi(404, 'NAO_ENCONTRADO', 'Ligação não encontrada.'),
    );
    await abrir();
    await clicar('ligacao-remover');

    // Act
    await clicar('ligacoes-confirmar');

    // Assert
    expect(elemento('ligacoes-confirmar-remocao').textContent).toContain('Ligação não encontrada.');
    expect(elemento('ligacoes-sucesso')).toBeNull();
  });

  it('com o armazém inativo, avisa e não deixa criar nem remover', async () => {
    // Act
    await abrir([ligacao('3', '10')], { ...armazem, ativo: false });

    // Assert
    expect(elemento('ligacoes-armazem-inativo')).not.toBeNull();
    expect(elemento<HTMLSelectElement>('ligacoes-origem').disabled).toBe(true);
    expect(elemento('ligacoes-guardar').disabled).toBe(true);
    expect(elemento('ligacao-remover').disabled).toBe(true);
  });

  it('avisa quando o armazém tem mais de 100 localizações', async () => {
    // Arrange
    localizacoesService.listarLocalizacoes.mockResolvedValue(pagina(localizacoes, '101'));

    // Act
    await abrir();

    // Assert
    expect(elemento('ligacoes-incompleto')).not.toBeNull();
  });

  it('mostra o erro da API ao carregar', async () => {
    // Arrange
    localizacoesService.listarLocalizacoes.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );

    // Act
    await abrir();

    // Assert
    expect(ecra.textContent).toContain('Não tem permissão para esta operação.');
  });

  it('avisa quem o abriu quando se carrega em Fechar', async () => {
    // Arrange
    await abrir();
    const fechado = vi.fn();
    fixture.componentInstance.fechado.subscribe(fechado);

    // Act
    elemento('ligacoes-fechar').click();

    // Assert
    expect(fechado).toHaveBeenCalledTimes(1);
  });
});
