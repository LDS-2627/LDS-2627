import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AlocacaoStock } from '../../../models/alocacaoStock';
import { ErroApi } from '../../../models/erro-api';
import { ExistenciaPesquisa } from '../../../models/inventario';
import { Localizacao } from '../../../models/localizacao';
import { Pagina } from '../../../models/tipos-api';
import { LocalizacaoService } from '../../../services/localizacao';
import { StockService } from '../../../services/stockService';
import { Alocacao } from './alocacao';

// Origem: 30 unidades do lote 2^53 + 1, na localização A-01 (ID 7) do armazém 3.
const ORIGEM: ExistenciaPesquisa = {
  artigoId: '1',
  nomeArtigo: 'Caixa arquivo',
  unidade: 'Unidade',
  loteId: '9007199254740993',
  referenciaLote: 'L-26-01',
  validade: null,
  armazemId: '3',
  localizacaoId: '7',
  codigoLocalizacao: 'A-01',
  quantidade: '30',
};

function localizacao(localizacaoId: string, codigo: string): Localizacao {
  return { localizacaoId, armazemId: '3', codigo, tipo: 'Prateleira', ativo: true };
}

function paginaDestinos(
  itens: Localizacao[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<Localizacao> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

// A API devolve a própria origem entre as localizações ativas do armazém.
const DESTINOS = paginaDestinos([
  localizacao('7', 'A-01'),
  localizacao('8', 'A-02'),
  localizacao('9', 'A-03'),
]);

const RESPOSTA: AlocacaoStock = {
  loteId: '9007199254740993',
  origem: { localizacaoId: '7', quantidade: '25', versao: '4' },
  destino: { localizacaoId: '8', quantidade: '5', versao: '1' },
};

describe('Alocacao', () => {
  let fixture: ComponentFixture<Alocacao>;
  let ecra: HTMLElement;
  let stock: { pesquisarExistencias: ReturnType<typeof vi.fn>; alocar: ReturnType<typeof vi.fn> };
  let localizacoes: { listarLocalizacoes: ReturnType<typeof vi.fn> };

  function elemento<T extends HTMLElement = HTMLElement>(testId: string): T | null {
    return ecra.querySelector<T>(`[data-testid="${testId}"]`);
  }

  async function clicar(testId: string): Promise<void> {
    elemento(testId)!.click();
    await fixture.whenStable();
  }

  function codigosDestinos(): string[] {
    const linhas = ecra.querySelectorAll('[data-testid="alocacao-destinos"] tbody tr');
    return Array.from(linhas, (linha) => linha.querySelector('td')!.textContent!.trim());
  }

  async function escolherDestino(codigo: string): Promise<void> {
    const linhas = ecra.querySelectorAll('[data-testid="alocacao-destinos"] tbody tr');
    const linha = Array.from(linhas).find((l) => l.textContent!.includes(codigo))!;
    linha.querySelector<HTMLButtonElement>('button')!.click();
    await fixture.whenStable();
  }

  async function escrever(quantidade: string): Promise<void> {
    const campo = elemento<HTMLInputElement>('alocacao-quantidade')!;
    campo.value = quantidade;
    campo.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  // Origem escolhida na pesquisa, destino A-02 e quantidade escrita.
  async function prepararFormulario(quantidade = '5'): Promise<void> {
    await clicar('existencias-alocar');
    await escolherDestino('A-02');
    await escrever(quantidade);
  }

  function botaoAlocar(): HTMLButtonElement {
    return elemento<HTMLButtonElement>('alocacao-submeter')!;
  }

  beforeEach(async () => {
    stock = {
      pesquisarExistencias: vi.fn().mockResolvedValue({
        itens: [ORIGEM],
        numeroPagina: 1,
        tamanhoPagina: 10,
        total: '1',
      }),
      alocar: vi.fn(),
    };
    localizacoes = { listarLocalizacoes: vi.fn().mockResolvedValue(DESTINOS) };

    await TestBed.configureTestingModule({
      imports: [Alocacao],
      providers: [
        { provide: StockService, useValue: stock },
        { provide: LocalizacaoService, useValue: localizacoes },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Alocacao);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  describe('TC-UT-WEB-STK-004 — Escolha da origem e dos destinos', () => {
    it('escolher a origem pede as localizações ativas do armazém do lote e exclui a origem', async () => {
      // Arrange — o ecrã abre na pesquisa de existências

      // Act
      await clicar('existencias-alocar');

      // Assert
      expect(localizacoes.listarLocalizacoes).toHaveBeenCalledWith({
        numeroPagina: 1,
        tamanhoPagina: 10,
        armazemId: '3',
        ativa: true,
      });
      expect(codigosDestinos()).toEqual(['A-02', 'A-03']);
      expect(elemento('alocacao-origem-disponivel')!.textContent).toContain('30 Unidade');
    });

    it('avisa que não há destinos quando o armazém só tem a localização de origem', async () => {
      // Arrange
      localizacoes.listarLocalizacoes.mockResolvedValue(paginaDestinos([localizacao('7', 'A-01')]));

      // Act
      await clicar('existencias-alocar');

      // Assert
      expect(elemento('alocacao-sem-destinos')).not.toBeNull();
      expect(elemento('alocacao-destinos')).toBeNull();
    });

    it('a página seguinte pede a página 2 e mantém o destino já escolhido', async () => {
      // Arrange
      localizacoes.listarLocalizacoes.mockResolvedValue(
        paginaDestinos([localizacao('8', 'A-02')], '15'),
      );
      await clicar('existencias-alocar');
      await escolherDestino('A-02');
      localizacoes.listarLocalizacoes.mockResolvedValue(
        paginaDestinos([localizacao('20', 'B-01')], '15', 2),
      );

      // Act
      await clicar('alocacao-destinos-pagina-seguinte');

      // Assert
      expect(localizacoes.listarLocalizacoes).toHaveBeenLastCalledWith({
        numeroPagina: 2,
        tamanhoPagina: 10,
        armazemId: '3',
        ativa: true,
      });
      expect(elemento('alocacao-destinos-estado-pagina')!.textContent).toContain('Página 2 de 2');
      expect(elemento('alocacao-destino-escolhido')!.textContent).toContain('A-02');
    });
  });

  describe('TC-UT-WEB-STK-005 — Ativação do botão Alocar', () => {
    it.each<[string, boolean]>([
      ['', true],
      ['0', true],
      ['1', false],
      ['30', false],
      ['31', true],
      ['1.5', true],
    ])(
      'com a quantidade "%s" e 30 disponíveis, o botão fica desativado: %s',
      async (quantidade, desativado) => {
        // Arrange
        await clicar('existencias-alocar');
        await escolherDestino('A-02');

        // Act
        await escrever(quantidade);

        // Assert
        expect(botaoAlocar().disabled).toBe(desativado);
      },
    );

    it('sem destino escolhido, o botão fica desativado mesmo com uma quantidade válida', async () => {
      // Arrange
      await clicar('existencias-alocar');

      // Act
      await escrever('5');

      // Assert
      expect(botaoAlocar().disabled).toBe(true);
    });

    it('uma quantidade acima da disponível mostra a mensagem com o disponível na origem', async () => {
      // Arrange
      await clicar('existencias-alocar');

      // Act
      await escrever('31');

      // Assert
      expect(elemento('alocacao-quantidade-erro')!.textContent).toContain(
        'A quantidade não pode exceder a disponível na origem (30 Unidade).',
      );
    });
  });

  describe('TC-UT-WEB-STK-006 — Alocação com sucesso', () => {
    it('envia o pedido com a origem, o destino e a quantidade e mostra as quantidades da API', async () => {
      // Arrange
      await prepararFormulario('5');
      stock.alocar.mockResolvedValue(RESPOSTA);

      // Act
      await clicar('alocacao-submeter');

      // Assert
      expect(stock.alocar).toHaveBeenCalledWith({
        loteId: '9007199254740993',
        localizacaoOrigemId: '7',
        localizacaoDestinoId: '8',
        quantidade: '5',
      });
      expect(elemento('alocacao-sucesso')).not.toBeNull();
      expect(elemento('alocacao-resultado-origem')!.textContent).toContain('A-01');
      expect(elemento('alocacao-resultado-origem')!.textContent).toContain('25 Unidade');
      expect(elemento('alocacao-resultado-destino')!.textContent).toContain('A-02');
      expect(elemento('alocacao-resultado-destino')!.textContent).toContain('5 Unidade');
    });

    it('um duplo clique em Alocar envia um só pedido', async () => {
      // Arrange
      await prepararFormulario('5');
      stock.alocar.mockResolvedValue(RESPOSTA);

      // Act
      botaoAlocar().click();
      botaoAlocar().click();
      await fixture.whenStable();

      // Assert
      expect(stock.alocar).toHaveBeenCalledTimes(1);
    });
  });

  describe('TC-UT-WEB-STK-007 — Conflito de versão (409)', () => {
    it('mostra o aviso para voltar a consultar em vez da mensagem de erro genérica', async () => {
      // Arrange
      await prepararFormulario('5');
      stock.alocar.mockRejectedValue(
        new ErroApi(409, 'VERSAO_STOCK_DIVERGENTE', 'O stock foi alterado.'),
      );

      // Act
      await clicar('alocacao-submeter');

      // Assert
      expect(elemento('alocacao-conflito')).not.toBeNull();
      expect(elemento('mensagem-erro')).toBeNull();
      expect(elemento('alocacao-sucesso')).toBeNull();
    });

    it('voltar a consultar regressa à pesquisa e pede as existências de novo', async () => {
      // Arrange
      await prepararFormulario('5');
      stock.alocar.mockRejectedValue(
        new ErroApi(409, 'VERSAO_STOCK_DIVERGENTE', 'O stock foi alterado.'),
      );
      await clicar('alocacao-submeter');

      // Act
      await clicar('alocacao-voltar-consultar');

      // Assert
      expect(elemento('alocacao-instrucao-origem')).not.toBeNull();
      expect(elemento('alocacao-origem')).toBeNull();
      expect(stock.pesquisarExistencias).toHaveBeenCalledTimes(2);
    });
  });

  describe('TC-UT-WEB-STK-008 — Recusa da alocação pela API (422)', () => {
    it('mostra a mensagem da API e mantém a origem, o destino e a quantidade', async () => {
      // Arrange
      await prepararFormulario('5');
      stock.alocar.mockRejectedValue(
        new ErroApi(422, 'ENTIDADE_IMPROCESSAVEL', 'A localização de destino está inativa.'),
      );

      // Act
      await clicar('alocacao-submeter');

      // Assert
      expect(elemento('mensagem-erro')!.textContent).toContain(
        'A localização de destino está inativa.',
      );
      expect(elemento('alocacao-conflito')).toBeNull();
      expect(elemento('alocacao-origem-codigo')!.textContent).toContain('A-01');
      expect(elemento('alocacao-destino-escolhido')!.textContent).toContain('A-02');
      expect(elemento<HTMLInputElement>('alocacao-quantidade')!.value).toBe('5');
    });
  });
});
