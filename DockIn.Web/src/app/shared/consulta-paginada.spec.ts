import { ErroApi } from '../models/erro-api';
import { Pagina } from '../models/tipos-api';
import { ConsultaPaginada } from './consulta-paginada';

type Obter = (pagina: number, tamanho: number, pesquisa: string) => Promise<Pagina<string>>;

function pagina(itens: string[], total: string, numeroPagina = 1): Pagina<string> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('ConsultaPaginada', () => {
  let obter: ReturnType<typeof vi.fn<Obter>>;
  let consulta: ConsultaPaginada<Pagina<string>>;

  beforeEach(() => {
    obter = vi.fn<Obter>().mockResolvedValue(pagina(['a'], '1'));
    consulta = new ConsultaPaginada<Pagina<string>>(obter);
  });

  it('TC-UT-WEB-STK-004 — antes da primeira consulta não tem resultado nem páginas', () => {
    // Arrange — consulta acabada de criar

    // Act
    const total = consulta.totalPaginas();

    // Assert
    expect(total).toBe(0);
    expect(consulta.resultado()).toBeNull();
  });

  it('TC-UT-WEB-STK-005 — pesquisa a primeira página sem espaços nas pontas', async () => {
    // Arrange
    const termo = '  CaIxA ';

    // Act
    await consulta.pesquisar(termo);

    // Assert
    expect(obter).toHaveBeenCalledExactlyOnceWith(1, 10, 'CaIxA');
    expect(consulta.resultado()?.itens).toEqual(['a']);
  });

  it('TC-UT-WEB-STK-006 — mudar de página mantém o termo da última pesquisa', async () => {
    // Arrange
    await consulta.pesquisar('caixa');

    // Act
    await consulta.irParaPagina(2);

    // Assert
    expect(obter).toHaveBeenLastCalledWith(2, 10, 'caixa');
  });

  it.each([
    ['0', 1],
    ['1', 1],
    ['9', 1],
    ['10', 1],
    ['11', 2],
  ])('TC-UT-WEB-STK-007 — %s registos ocupam %i página(s)', async (total, esperado) => {
    // Arrange
    obter.mockResolvedValue(pagina([], total));

    // Act
    await consulta.irParaPagina(1);

    // Assert
    expect(consulta.totalPaginas()).toBe(esperado);
  });

  it('TC-UT-WEB-STK-008 — uma falha mostra o erro e retira os dados anteriores', async () => {
    // Arrange
    const erro = new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.');
    await consulta.irParaPagina(1);
    obter.mockRejectedValue(erro);

    // Act
    await consulta.irParaPagina(2);

    // Assert
    expect(consulta.erro()).toBe(erro);
    expect(consulta.resultado()).toBeNull();
    expect(consulta.aCarregar()).toBe(false);
  });

  it('TC-UT-WEB-STK-009 — uma nova consulta com sucesso limpa o erro anterior', async () => {
    // Arrange
    obter.mockRejectedValueOnce(new Error('falha'));
    await consulta.irParaPagina(1);

    // Act
    await consulta.irParaPagina(1);

    // Assert
    expect(consulta.erro()).toBeNull();
    expect(consulta.resultado()?.itens).toEqual(['a']);
  });

  it('TC-UT-WEB-STK-010 — um pedido em curso impede outra pesquisa', async () => {
    // Arrange
    let concluir!: (p: Pagina<string>) => void;
    obter.mockReturnValueOnce(new Promise((resolve) => (concluir = resolve)));
    const emCurso = consulta.pesquisar('primeiro');

    // Act
    await consulta.pesquisar('segundo');

    // Assert
    expect(obter).toHaveBeenCalledExactlyOnceWith(1, 10, 'primeiro');
    concluir(pagina(['a'], '1'));
    await emCurso;
  });

  it('TC-UT-WEB-STK-011 — um pedido em curso impede a mudança de página', async () => {
    // Arrange
    let concluir!: (p: Pagina<string>) => void;
    obter.mockReturnValueOnce(new Promise((resolve) => (concluir = resolve)));
    const emCurso = consulta.irParaPagina(1);

    // Act
    await consulta.irParaPagina(2);

    // Assert
    expect(obter).toHaveBeenCalledExactlyOnceWith(1, 10, '');
    concluir(pagina(['a'], '1'));
    await emCurso;
  });

  it('TC-UT-WEB-STK-012 — uma página que ficou sem registos volta à primeira', async () => {
    // Arrange
    obter.mockResolvedValueOnce(pagina([], '1', 2));

    // Act
    await consulta.irParaPagina(2);

    // Assert
    expect(obter).toHaveBeenLastCalledWith(1, 10, '');
    expect(consulta.resultado()?.numeroPagina).toBe(1);
  });
});
