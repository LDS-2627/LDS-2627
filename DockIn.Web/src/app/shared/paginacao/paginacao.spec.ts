import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Paginacao } from './paginacao';

describe('Paginacao', () => {
  let component: Paginacao;
  let fixture: ComponentFixture<Paginacao>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Paginacao],
    }).compileComponents();

    fixture = TestBed.createComponent(Paginacao);
    fixture.componentRef.setInput('prefixo', 'teste');
    fixture.componentRef.setInput('totalPaginas', 3);
    component = fixture.componentInstance;
  });

  async function abrirNaPagina(numeroPagina: number): Promise<void> {
    fixture.componentRef.setInput('pagina', {
      itens: [],
      numeroPagina,
      tamanhoPagina: 10,
      total: '21',
    });
    await fixture.whenStable();
  }

  function botao(nome: string): HTMLButtonElement {
    const ecra = fixture.nativeElement as HTMLElement;
    return ecra.querySelector<HTMLButtonElement>(`[data-testid="teste-pagina-${nome}"]`)!;
  }

  it('should create', async () => {
    await abrirNaPagina(1);
    expect(component).toBeTruthy();
  });

  it.each([
    [1, true, false],
    [2, false, false],
    [3, false, true],
  ])(
    'TC-UT-WEB-STK-013 — na página %i de 3, Anterior desativado=%s e Seguinte desativado=%s',
    async (numeroPagina, anterior, seguinte) => {
      // Arrange — página vinda do it.each

      // Act
      await abrirNaPagina(numeroPagina);

      // Assert
      expect(botao('anterior').disabled).toBe(anterior);
      expect(botao('seguinte').disabled).toBe(seguinte);
    },
  );

  it.each([
    ['anterior', 1],
    ['seguinte', 3],
  ])('TC-UT-WEB-STK-014 — o botão %s pede a página %i', async (nome, esperada) => {
    // Arrange
    const pedida = vi.fn();
    component.mudarPagina.subscribe(pedida);
    await abrirNaPagina(2);

    // Act
    botao(nome).click();

    // Assert
    expect(pedida).toHaveBeenCalledExactlyOnceWith(esperada);
  });
});
