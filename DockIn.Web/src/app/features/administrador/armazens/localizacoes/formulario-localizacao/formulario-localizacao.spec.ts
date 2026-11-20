import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../../../models/armazem';
import { ErroApi } from '../../../../../models/erro-api';
import { Localizacao } from '../../../../../models/localizacao';
import { LocalizacaoService } from '../../../../../services/localizacao';
import { FormularioLocalizacao } from './formulario-localizacao';

const armazem: Armazem = { id: '9007199254740995', nome: 'A-01', descricao: null, ativo: true };

function localizacao(dados: Partial<Localizacao> = {}): Localizacao {
  return {
    localizacaoId: '9007199254740993',
    armazemId: armazem.id,
    codigo: 'REC-01',
    tipo: 'Entrada',
    ativo: true,
    ...dados,
  };
}

describe('TC-UT-WEB-ARM-008 — FormularioLocalizacao (W-ADM-04)', () => {
  let fixture: ComponentFixture<FormularioLocalizacao>;
  let ecra: HTMLElement;
  let service: {
    criarLocalizacao: ReturnType<typeof vi.fn>;
    atualizarLocalizacao: ReturnType<typeof vi.fn>;
  };
  let guardado: ReturnType<typeof vi.fn<(localizacao: Localizacao) => void>>;
  let cancelado: ReturnType<typeof vi.fn<() => void>>;

  async function abrir(aEditar: Localizacao | null = null): Promise<void> {
    fixture = TestBed.createComponent(FormularioLocalizacao);
    fixture.componentRef.setInput('armazem', armazem);
    fixture.componentRef.setInput('localizacao', aEditar);
    fixture.componentInstance.guardado.subscribe(guardado);
    fixture.componentInstance.cancelado.subscribe(cancelado);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function campo<T extends HTMLElement = HTMLInputElement>(testid: string): T {
    return ecra.querySelector<T>(`[data-testid="${testid}"]`)!;
  }

  async function escrever(valor: string): Promise<void> {
    const caixa = campo('formulario-localizacao-codigo');
    caixa.value = valor;
    caixa.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function escolherTipo(valor: string): Promise<void> {
    const caixa = campo<HTMLSelectElement>('formulario-localizacao-tipo');
    caixa.value = valor;
    caixa.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  async function guardar(): Promise<void> {
    campo<HTMLButtonElement>('formulario-localizacao-guardar').click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = { criarLocalizacao: vi.fn(), atualizarLocalizacao: vi.fn() };
    guardado = vi.fn<(localizacao: Localizacao) => void>();
    cancelado = vi.fn<() => void>();

    await TestBed.configureTestingModule({
      imports: [FormularioLocalizacao],
      providers: [{ provide: LocalizacaoService, useValue: service }],
    }).compileComponents();
  });

  it('abre vazio para criar, com o armazém da lista e os tipos do protótipo', async () => {
    // Act
    await abrir();

    // Assert
    expect(campo('formulario-localizacao-titulo').textContent).toContain('Criar localização');
    expect(campo('formulario-localizacao-codigo').value).toBe('');
    expect(campo('formulario-localizacao-armazem').value).toBe('A-01');
    expect(campo('formulario-localizacao-armazem').disabled).toBe(true);
    const tipos = Array.from(campo<HTMLSelectElement>('formulario-localizacao-tipo').options)
      .map((o) => o.value)
      .filter((v) => v !== '');
    expect(tipos).toEqual(['Entrada', 'Armazenamento', 'Preparação', 'Saída']);
  });

  it('abre com os dados da localização para editar', async () => {
    // Act
    await abrir(localizacao({ codigo: 'COR-01', tipo: 'Armazenamento' }));

    // Assert
    expect(campo('formulario-localizacao-titulo').textContent).toContain('Editar localização');
    expect(campo('formulario-localizacao-codigo').value).toBe('COR-01');
    expect(campo<HTMLSelectElement>('formulario-localizacao-tipo').value).toBe('Armazenamento');
  });

  it('ao editar uma localização com um tipo fora da lista, mostra esse tipo selecionado', async () => {
    // Act
    await abrir(localizacao({ codigo: 'E2E-A1', tipo: 'Prateleira' }));

    // Assert
    const caixa = campo<HTMLSelectElement>('formulario-localizacao-tipo');
    const tipos = Array.from(caixa.options)
      .map((o) => o.value)
      .filter((v) => v !== '');
    expect(tipos).toEqual(['Entrada', 'Armazenamento', 'Preparação', 'Saída', 'Prateleira']);
    expect(caixa.value).toBe('Prateleira');
  });

  it('ao editar uma localização com um tipo fora da lista, guarda o tipo atual', async () => {
    // Arrange
    const atual = localizacao({ codigo: 'E2E-A1', tipo: 'Prateleira' });
    service.atualizarLocalizacao.mockResolvedValue({ ...atual, codigo: 'E2E-A2' });
    await abrir(atual);
    await escrever('E2E-A2');

    // Act
    await guardar();

    // Assert
    expect(service.atualizarLocalizacao).toHaveBeenCalledWith('9007199254740993', {
      codigo: 'E2E-A2',
      tipo: 'Prateleira',
    });
  });

  it.each([
    ['', 'Entrada'],
    ['   ', 'Entrada'],
    ['REC-01', ''],
  ])('não deixa guardar com o código "%s" e o tipo "%s"', async (codigo, tipo) => {
    // Arrange
    await abrir();

    // Act
    await escrever(codigo);
    await escolherTipo(tipo);

    // Assert
    expect(campo<HTMLButtonElement>('formulario-localizacao-guardar').disabled).toBe(true);
  });

  it('cria no armazém da lista, com o código sem espaços nas pontas', async () => {
    // Arrange
    const criada = localizacao();
    service.criarLocalizacao.mockResolvedValue(criada);
    await abrir();
    await escrever('  REC-01 ');
    await escolherTipo('Entrada');

    // Act
    await guardar();

    // Assert
    expect(service.criarLocalizacao).toHaveBeenCalledWith({
      armazemId: '9007199254740995',
      codigo: 'REC-01',
      tipo: 'Entrada',
    });
    expect(guardado).toHaveBeenCalledWith(criada);
  });

  it('edita a localização aberta, com o ID em texto', async () => {
    // Arrange
    const editada = localizacao({ codigo: 'REC-02' });
    service.atualizarLocalizacao.mockResolvedValue(editada);
    await abrir(localizacao());
    await escrever('REC-02');

    // Act
    await guardar();

    // Assert
    expect(service.atualizarLocalizacao).toHaveBeenCalledWith('9007199254740993', {
      codigo: 'REC-02',
      tipo: 'Entrada',
    });
    expect(service.criarLocalizacao).not.toHaveBeenCalled();
    expect(guardado).toHaveBeenCalledWith(editada);
  });

  it('desativa o botão enquanto espera pela resposta da API', async () => {
    // Arrange
    service.criarLocalizacao.mockReturnValue(new Promise(() => undefined));
    await abrir();
    await escrever('REC-01');
    await escolherTipo('Entrada');

    // Act
    campo<HTMLButtonElement>('formulario-localizacao-guardar').click();
    fixture.detectChanges();

    // Assert
    const botao = campo<HTMLButtonElement>('formulario-localizacao-guardar');
    expect(botao.disabled).toBe(true);
    expect(botao.textContent).toContain('A guardar…');
    expect(campo<HTMLButtonElement>('formulario-localizacao-cancelar').disabled).toBe(true);
  });

  it.each([
    [409, 'REFERENCIA_DUPLICADA', 'O código já existe neste armazém.'],
    [409, 'RECURSO_INATIVO', 'O armazém está inativo.'],
  ])(
    'mostra o erro %i %s da API e não dá a localização como guardada',
    async (status, codigo, mensagem) => {
      // Arrange
      service.criarLocalizacao.mockRejectedValue(new ErroApi(status, codigo, mensagem));
      await abrir();
      await escrever('REC-01');
      await escolherTipo('Entrada');

      // Act
      await guardar();

      // Assert
      expect(ecra.textContent).toContain(mensagem);
      expect(guardado).not.toHaveBeenCalled();
      expect(campo<HTMLButtonElement>('formulario-localizacao-guardar').disabled).toBe(false);
    },
  );

  it('cancela sem chamar a API', async () => {
    // Arrange
    await abrir(localizacao());

    // Act
    campo<HTMLButtonElement>('formulario-localizacao-cancelar').click();
    await fixture.whenStable();

    // Assert
    expect(cancelado).toHaveBeenCalled();
    expect(service.atualizarLocalizacao).not.toHaveBeenCalled();
  });
});
