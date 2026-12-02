import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../../models/armazem';
import { ErroApi } from '../../../../models/erro-api';
import { ArmazemService } from '../../../../services/armazem';
import { FormularioArmazem } from './formulario-armazem';

function armazem(dados: Partial<Armazem> = {}): Armazem {
  return { id: '9007199254740993', nome: 'A-01', descricao: 'Receção', ativo: true, ...dados };
}

describe('TC-UT-WEB-ARM-003 — FormularioArmazem (criar / editar)', () => {
  let fixture: ComponentFixture<FormularioArmazem>;
  let ecra: HTMLElement;
  let service: {
    criarArmazem: ReturnType<typeof vi.fn>;
    atualizarArmazem: ReturnType<typeof vi.fn>;
  };
  let guardado: ReturnType<typeof vi.fn<(armazem: Armazem) => void>>;
  let cancelado: ReturnType<typeof vi.fn<() => void>>;

  async function abrir(aEditar: Armazem | null = null): Promise<void> {
    fixture = TestBed.createComponent(FormularioArmazem);
    fixture.componentRef.setInput('armazem', aEditar);
    fixture.componentInstance.guardado.subscribe(guardado);
    fixture.componentInstance.cancelado.subscribe(cancelado);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function campo(testid: string): HTMLInputElement {
    return ecra.querySelector<HTMLInputElement>(`[data-testid="${testid}"]`)!;
  }

  async function escrever(testid: string, valor: string): Promise<void> {
    const caixa = campo(testid);
    caixa.value = valor;
    caixa.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function clicar(testid: string): Promise<void> {
    campo(testid).click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = { criarArmazem: vi.fn(), atualizarArmazem: vi.fn() };
    guardado = vi.fn<(armazem: Armazem) => void>();
    cancelado = vi.fn<() => void>();

    await TestBed.configureTestingModule({
      imports: [FormularioArmazem],
      providers: [{ provide: ArmazemService, useValue: service }],
    }).compileComponents();
  });

  it('abre vazio para criar um armazém', async () => {
    // Act
    await abrir();

    // Assert
    expect(campo('formulario-armazem-titulo').textContent).toContain('Criar armazém');
    expect(campo('formulario-armazem-nome').value).toBe('');
    expect(campo('formulario-armazem-descricao').value).toBe('');
  });

  it('abre com os dados do armazém para editar', async () => {
    // Act
    await abrir(armazem());

    // Assert
    expect(campo('formulario-armazem-titulo').textContent).toContain('Editar armazém');
    expect(campo('formulario-armazem-nome').value).toBe('A-01');
    expect(campo('formulario-armazem-descricao').value).toBe('Receção');
  });

  it.each([[''], ['   ']])('não deixa guardar com o nome "%s"', async (nome) => {
    // Arrange
    await abrir();

    // Act
    await escrever('formulario-armazem-nome', nome);

    // Assert
    expect(campo('formulario-armazem-guardar').disabled).toBe(true);
  });

  it('cria com o texto sem espaços nas pontas e descrição vazia como null', async () => {
    // Arrange
    const criado = armazem({ id: '7', nome: 'A-02', descricao: null });
    service.criarArmazem.mockResolvedValue(criado);
    await abrir();
    await escrever('formulario-armazem-nome', '  A-02 ');
    await escrever('formulario-armazem-descricao', '   ');

    // Act
    await clicar('formulario-armazem-guardar');

    // Assert
    expect(service.criarArmazem).toHaveBeenCalledWith({ nome: 'A-02', descricao: null });
    expect(guardado).toHaveBeenCalledWith(criado);
  });

  it('edita o armazém aberto, com o ID em texto', async () => {
    // Arrange
    const editado = armazem({ nome: 'A-01 Norte' });
    service.atualizarArmazem.mockResolvedValue(editado);
    await abrir(armazem());
    await escrever('formulario-armazem-nome', 'A-01 Norte');

    // Act
    await clicar('formulario-armazem-guardar');

    // Assert
    expect(service.atualizarArmazem).toHaveBeenCalledWith('9007199254740993', {
      nome: 'A-01 Norte',
      descricao: 'Receção',
    });
    expect(service.criarArmazem).not.toHaveBeenCalled();
    expect(guardado).toHaveBeenCalledWith(editado);
  });

  it('desativa o botão enquanto espera pela resposta da API', async () => {
    // Arrange
    service.criarArmazem.mockReturnValue(new Promise(() => undefined));
    await abrir();
    await escrever('formulario-armazem-nome', 'A-02');

    // Act
    campo('formulario-armazem-guardar').click();
    fixture.detectChanges();

    // Assert
    expect(campo('formulario-armazem-guardar').disabled).toBe(true);
    expect(campo('formulario-armazem-guardar').textContent).toContain('A guardar…');
    expect(campo('formulario-armazem-cancelar').disabled).toBe(true);
  });

  it('mostra o erro da API e não dá o armazém como guardado', async () => {
    // Arrange
    service.criarArmazem.mockRejectedValue(
      new ErroApi(400, 'VALIDACAO', 'O pedido contém dados inválidos.', undefined, {
        nome: ['O nome do armazém é obrigatório.'],
      }),
    );
    await abrir();
    await escrever('formulario-armazem-nome', 'A-02');

    // Act
    await clicar('formulario-armazem-guardar');

    // Assert
    expect(ecra.textContent).toContain('O nome do armazém é obrigatório.');
    expect(guardado).not.toHaveBeenCalled();
    expect(campo('formulario-armazem-guardar').disabled).toBe(false);
  });

  it('cancela sem chamar a API', async () => {
    // Arrange
    await abrir(armazem());

    // Act
    await clicar('formulario-armazem-cancelar');

    // Assert
    expect(cancelado).toHaveBeenCalled();
    expect(service.atualizarArmazem).not.toHaveBeenCalled();
  });
});
