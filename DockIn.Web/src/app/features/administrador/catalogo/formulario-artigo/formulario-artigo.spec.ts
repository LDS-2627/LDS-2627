import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErroApi } from '../../../../models/erro-api';
import { Artigo } from '../../../../models/inventario';
import { CatalogoService } from '../../../../services/catalogo';
import { FormularioArtigo } from './formulario-artigo';

function artigo(dados: Partial<Artigo> = {}): Artigo {
  return {
    id: '9007199254740993',
    nome: 'Caixa arquivo',
    descricao: 'Cartão A4',
    unidade: 'Unidade',
    requerValidade: false,
    nivelMinimoStock: '20.000',
    ativo: true,
    ...dados,
  };
}

describe('TC-UT-WEB-ART-003 — FormularioArtigo (criar / editar)', () => {
  let fixture: ComponentFixture<FormularioArtigo>;
  let ecra: HTMLElement;
  let service: { criarArtigo: ReturnType<typeof vi.fn>; atualizarArtigo: ReturnType<typeof vi.fn> };
  let guardado: ReturnType<typeof vi.fn<(artigo: Artigo) => void>>;
  let cancelado: ReturnType<typeof vi.fn<() => void>>;

  async function abrir(aEditar: Artigo | null = null): Promise<void> {
    fixture = TestBed.createComponent(FormularioArtigo);
    fixture.componentRef.setInput('artigo', aEditar);
    fixture.componentInstance.guardado.subscribe(guardado);
    fixture.componentInstance.cancelado.subscribe(cancelado);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function campo<T extends HTMLElement = HTMLInputElement>(testid: string): T {
    return ecra.querySelector<T>(`[data-testid="${testid}"]`)!;
  }

  async function escrever(testid: string, valor: string): Promise<void> {
    const caixa = campo(testid);
    caixa.value = valor;
    caixa.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function escolherUnidade(unidade: string): Promise<void> {
    const lista = campo<HTMLSelectElement>('formulario-artigo-unidade');
    lista.value = unidade;
    lista.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  async function clicar(testid: string): Promise<void> {
    campo(testid).click();
    await fixture.whenStable();
  }

  // Preenche um artigo válido; cada teste muda só o que lhe interessa.
  async function preencherValido(): Promise<void> {
    await escrever('formulario-artigo-nome', '  Detergente  ');
    await escolherUnidade('Litro');
    await escrever('formulario-artigo-nivel-minimo', '5.000');
    await clicar('formulario-artigo-exige-validade');
  }

  function botaoGuardar(): HTMLButtonElement {
    return campo<HTMLButtonElement>('formulario-artigo-guardar');
  }

  beforeEach(async () => {
    service = { criarArtigo: vi.fn(), atualizarArtigo: vi.fn() };
    guardado = vi.fn<(artigo: Artigo) => void>();
    cancelado = vi.fn<() => void>();

    await TestBed.configureTestingModule({
      imports: [FormularioArtigo],
      providers: [{ provide: CatalogoService, useValue: service }],
    }).compileComponents();
  });

  it('abre para criar sem unidade nem exigência de validade escolhidas', async () => {
    // Arrange — CatalogoService e eventos simulados no beforeEach

    // Act
    await abrir();

    // Assert
    expect(campo('formulario-artigo-titulo').textContent).toContain('Criar artigo');
    expect(campo<HTMLSelectElement>('formulario-artigo-unidade').value).toBe('');
    expect(campo('formulario-artigo-exige-validade').checked).toBe(false);
    expect(campo('formulario-artigo-nao-exige-validade').checked).toBe(false);
    expect(botaoGuardar().disabled).toBe(true);
  });

  it('oferece só as unidades Unidade, Caixa, Quilograma e Litro', async () => {
    // Arrange — CatalogoService e eventos simulados no beforeEach

    // Act
    await abrir();

    // Assert
    const opcoes = [...campo<HTMLSelectElement>('formulario-artigo-unidade').options]
      .filter((opcao) => opcao.value !== '')
      .map((opcao) => opcao.value);
    expect(opcoes).toEqual(['Unidade', 'Caixa', 'Quilograma', 'Litro']);
  });

  it('abre com os dados do artigo para editar, sem zeros decimais na unidade inteira', async () => {
    // Arrange — CatalogoService e eventos simulados no beforeEach

    // Act
    await abrir(artigo());

    // Assert
    expect(campo('formulario-artigo-titulo').textContent).toContain('Editar artigo');
    expect(campo('formulario-artigo-nome').value).toBe('Caixa arquivo');
    expect(campo('formulario-artigo-descricao').value).toBe('Cartão A4');
    expect(campo<HTMLSelectElement>('formulario-artigo-unidade').value).toBe('Unidade');
    expect(campo('formulario-artigo-nivel-minimo').value).toBe('20');
    expect(campo('formulario-artigo-nao-exige-validade').checked).toBe(true);
  });

  it('não deixa guardar enquanto a exigência de validade não for escolhida', async () => {
    // Arrange
    await abrir();
    await escrever('formulario-artigo-nome', 'Detergente');
    await escolherUnidade('Litro');

    // Act
    await escrever('formulario-artigo-nivel-minimo', '5');

    // Assert
    expect(botaoGuardar().disabled).toBe(true);
  });

  it.each([[''], ['   ']])('não deixa guardar com o nome "%s"', async (nome) => {
    // Arrange
    await abrir();
    await preencherValido();

    // Act
    await escrever('formulario-artigo-nome', nome);

    // Assert
    expect(botaoGuardar().disabled).toBe(true);
  });

  it.each([
    ['Unidade', '1', true],
    ['Unidade', '0.1', false],
    ['Caixa', '0', true],
    ['Caixa', '-1', false],
    ['Quilograma', '0.001', true],
    ['Quilograma', '0.0001', false],
    ['Litro', '999999999999999.999', true],
    ['Litro', '1000000000000000', false],
  ])(
    'com a unidade %s e o nível mínimo "%s", permite guardar = %s',
    async (unidade, minimo, permitido) => {
      // Arrange
      await abrir();
      await preencherValido();
      await escolherUnidade(unidade);

      // Act
      await escrever('formulario-artigo-nivel-minimo', minimo);

      // Assert
      expect(botaoGuardar().disabled).toBe(!permitido);
      expect(campo('formulario-artigo-erro-nivel-minimo') === null).toBe(permitido);
    },
  );

  it('volta a validar o nível mínimo quando a unidade muda', async () => {
    // Arrange
    await abrir();
    await preencherValido();
    await escrever('formulario-artigo-nivel-minimo', '2.5');

    // Act
    await escolherUnidade('Caixa');

    // Assert
    expect(campo('formulario-artigo-erro-nivel-minimo').textContent).toContain(
      'A unidade Caixa não aceita casas decimais.',
    );
    expect(botaoGuardar().disabled).toBe(true);
  });

  it('cria o artigo com os dados limpos e emite o artigo devolvido pela API', async () => {
    // Arrange
    const criado = artigo({ nome: 'Detergente', unidade: 'Litro', requerValidade: true });
    service.criarArtigo.mockResolvedValue(criado);
    await abrir();
    await preencherValido();

    // Act
    await clicar('formulario-artigo-guardar');

    // Assert
    expect(service.criarArtigo).toHaveBeenCalledWith({
      nome: 'Detergente',
      descricao: null,
      unidade: 'Litro',
      requerValidade: true,
      nivelMinimoStock: '5.000',
    });
    expect(guardado).toHaveBeenCalledWith(criado);
  });

  it('atualiza o artigo em edição pelo seu ID', async () => {
    // Arrange
    const original = artigo();
    service.atualizarArtigo.mockResolvedValue(original);
    await abrir(original);

    // Act
    await clicar('formulario-artigo-guardar');

    // Assert
    expect(service.atualizarArtigo).toHaveBeenCalledWith('9007199254740993', {
      nome: 'Caixa arquivo',
      descricao: 'Cartão A4',
      unidade: 'Unidade',
      requerValidade: false,
      nivelMinimoStock: '20',
    });
    expect(service.criarArtigo).not.toHaveBeenCalled();
  });

  it.each([
    ['UNIDADE_EM_USO', 'Não é possível alterar a unidade de medida de um artigo com lotes.'],
    ['VALIDADE_EM_USO', 'Não é possível alterar a exigência de validade de um artigo com lotes.'],
  ])('mostra a recusa %s da API e não emite guardado', async (codigo, mensagem) => {
    // Arrange
    service.atualizarArtigo.mockRejectedValue(new ErroApi(409, codigo, mensagem));
    await abrir(artigo());

    // Act
    await clicar('formulario-artigo-guardar');

    // Assert
    expect(ecra.querySelector('.alert-danger')!.textContent).toContain(mensagem);
    expect(guardado).not.toHaveBeenCalled();
  });

  it('emite cancelado sem chamar a API', async () => {
    // Arrange
    await abrir(artigo());

    // Act
    await clicar('formulario-artigo-cancelar');

    // Assert
    expect(cancelado).toHaveBeenCalledOnce();
    expect(service.atualizarArtigo).not.toHaveBeenCalled();
  });
});
