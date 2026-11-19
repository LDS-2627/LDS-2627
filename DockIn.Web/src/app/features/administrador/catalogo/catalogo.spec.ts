import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErroApi } from '../../../models/erro-api';
import { Artigo } from '../../../models/inventario';
import { Pagina } from '../../../models/tipos-api';
import { CatalogoService } from '../../../services/catalogo';
import { Catalogo } from './catalogo';

function artigo(dados: Partial<Artigo> = {}): Artigo {
  return {
    id: '1',
    nome: 'Caixa arquivo',
    descricao: null,
    unidade: 'Unidade',
    requerValidade: false,
    nivelMinimoStock: '20.000',
    ativo: true,
    ...dados,
  };
}

function pagina(itens: Artigo[], total = String(itens.length), numeroPagina = 1): Pagina<Artigo> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-ART-002 — Catalogo (W-ADM-06)', () => {
  let fixture: ComponentFixture<Catalogo>;
  let ecra: HTMLElement;
  let service: {
    listarArtigos: ReturnType<typeof vi.fn>;
    alterarEstadoArtigo: ReturnType<typeof vi.fn>;
  };

  async function abrir(primeiraPagina = pagina([artigo()])): Promise<void> {
    service.listarArtigos.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Catalogo);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  function elemento<T extends HTMLElement = HTMLElement>(testid: string): T | null {
    return ecra.querySelector<T>(`[data-testid="${testid}"]`);
  }

  async function clicar(testid: string): Promise<void> {
    elemento(testid)!.click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = { listarArtigos: vi.fn(), alterarEstadoArtigo: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Catalogo],
      providers: [{ provide: CatalogoService, useValue: service }],
    }).compileComponents();
  });

  it('abre com a primeira página de artigos ativos e inativos', async () => {
    // Arrange — CatalogoService simulado no beforeEach

    // Act
    await abrir(pagina([artigo({ requerValidade: true, ativo: false })]));

    // Assert
    expect(service.listarArtigos).toHaveBeenCalledWith({ numeroPagina: 1, tamanhoPagina: 10 });
    const linha = elemento('catalogo-tabela')!.querySelector('tbody tr')!.textContent!;
    expect(linha).toContain('Caixa arquivo');
    expect(linha).toContain('Unidade');
    expect(linha).toContain('20');
    expect(linha).not.toContain('20.000');
    expect(linha).toContain('Exige');
    expect(linha).toContain('Inativo');
    expect(linha).toContain('Reativar');
  });

  it.each([
    ['', undefined],
    ['ativos', true],
    ['inativos', false],
  ])('consulta com o estado "%s" (ativo = %s)', async (estado, ativo) => {
    // Arrange
    await abrir();
    const caixa = elemento<HTMLInputElement>('catalogo-pesquisa')!;
    caixa.value = 'Caixa';
    caixa.dispatchEvent(new Event('input'));
    const lista = elemento<HTMLSelectElement>('catalogo-estado')!;
    lista.value = estado;
    lista.dispatchEvent(new Event('change'));

    // Act
    await clicar('catalogo-consultar');

    // Assert
    expect(service.listarArtigos).toHaveBeenLastCalledWith({
      pesquisa: 'Caixa',
      ativo,
      numeroPagina: 1,
      tamanhoPagina: 10,
    });
  });

  it('distingue a lista vazia de um erro', async () => {
    // Arrange — CatalogoService simulado no beforeEach

    // Act
    await abrir(pagina([]));

    // Assert
    expect(elemento('catalogo-sem-resultados')).not.toBeNull();
    expect(ecra.querySelector('.alert-danger')).toBeNull();
  });

  it('mostra a mensagem de erro devolvida pela API', async () => {
    // Arrange
    service.listarArtigos.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'A gestão do catálogo exige Administrador na Web.'),
    );

    // Act
    fixture = TestBed.createComponent(Catalogo);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    // Assert
    expect(ecra.querySelector('.alert-danger')!.textContent).toContain(
      'A gestão do catálogo exige Administrador na Web.',
    );
    expect(elemento('catalogo-tabela')).toBeNull();
  });

  it('abre o formulário de criação e desativa as outras ações', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('catalogo-criar');

    // Assert
    expect(elemento('formulario-artigo-titulo')!.textContent).toContain('Criar artigo');
    expect(elemento<HTMLButtonElement>('artigo-editar')!.disabled).toBe(true);
    expect(elemento<HTMLButtonElement>('artigo-alterar-estado')!.disabled).toBe(true);
  });

  it('abre o formulário de edição com o artigo da linha', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('artigo-editar');

    // Assert
    expect(elemento('formulario-artigo-titulo')!.textContent).toContain('Editar artigo');
    expect(elemento<HTMLInputElement>('formulario-artigo-nome')!.value).toBe('Caixa arquivo');
  });

  it('pede confirmação antes de desativar e explica que nada é apagado', async () => {
    // Arrange
    await abrir();

    // Act
    await clicar('artigo-alterar-estado');

    // Assert
    expect(elemento('catalogo-confirmar-estado')!.textContent).toContain('não são apagados');
    expect(service.alterarEstadoArtigo).not.toHaveBeenCalled();
  });

  it('desativa depois de confirmar e volta a pedir a página', async () => {
    // Arrange
    await abrir();
    service.alterarEstadoArtigo.mockResolvedValue(artigo({ ativo: false }));
    await clicar('artigo-alterar-estado');

    // Act
    await clicar('catalogo-confirmar');

    // Assert
    expect(service.alterarEstadoArtigo).toHaveBeenCalledWith('1', false);
    expect(elemento('catalogo-sucesso')!.textContent).toContain('Artigo Caixa arquivo desativado.');
    expect(elemento('catalogo-confirmar-estado')).toBeNull();
    expect(service.listarArtigos).toHaveBeenCalledTimes(2);
  });

  it('reativa um artigo inativo depois de confirmar', async () => {
    // Arrange
    await abrir(pagina([artigo({ ativo: false })]));
    service.alterarEstadoArtigo.mockResolvedValue(artigo({ ativo: true }));
    await clicar('artigo-alterar-estado');

    // Act
    await clicar('catalogo-confirmar');

    // Assert
    expect(service.alterarEstadoArtigo).toHaveBeenCalledWith('1', true);
    expect(elemento('catalogo-sucesso')!.textContent).toContain('Artigo Caixa arquivo reativado.');
  });

  it('cancelar a confirmação não altera o estado', async () => {
    // Arrange
    await abrir();
    await clicar('artigo-alterar-estado');

    // Act
    await clicar('catalogo-cancelar-estado');

    // Assert
    expect(elemento('catalogo-confirmar-estado')).toBeNull();
    expect(service.alterarEstadoArtigo).not.toHaveBeenCalled();
  });

  it('mantém a confirmação aberta e mostra o erro quando a API recusa', async () => {
    // Arrange
    await abrir();
    service.alterarEstadoArtigo.mockRejectedValue(
      new ErroApi(404, 'ARTIGO_NAO_ENCONTRADO', 'O artigo com o ID 1 não foi encontrado.'),
    );
    await clicar('artigo-alterar-estado');

    // Act
    await clicar('catalogo-confirmar');

    // Assert
    expect(elemento('catalogo-confirmar-estado')!.textContent).toContain(
      'O artigo com o ID 1 não foi encontrado.',
    );
    expect(elemento('catalogo-sucesso')).toBeNull();
  });

  it('pagina pela API e desativa os botões nos limites', async () => {
    // Arrange
    await abrir(pagina([artigo()], '15'));
    service.listarArtigos.mockResolvedValue(pagina([artigo()], '15', 2));

    // Act
    await clicar('catalogo-pagina-seguinte');

    // Assert
    expect(service.listarArtigos).toHaveBeenLastCalledWith({ numeroPagina: 2, tamanhoPagina: 10 });
    expect(elemento('catalogo-estado-pagina')!.textContent).toContain('Página 2 de 2');
    expect(elemento<HTMLButtonElement>('catalogo-pagina-seguinte')!.disabled).toBe(true);
  });
});
