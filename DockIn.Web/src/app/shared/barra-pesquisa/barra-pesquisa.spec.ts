import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BarraPesquisa } from './barra-pesquisa';

describe('BarraPesquisa', () => {
  let component: BarraPesquisa;
  let fixture: ComponentFixture<BarraPesquisa>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BarraPesquisa],
    }).compileComponents();

    fixture = TestBed.createComponent(BarraPesquisa);
    fixture.componentRef.setInput('prefixo', 'teste');
    fixture.componentRef.setInput('rotulo', 'Pesquisar');
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('TC-UT-WEB-STK-015 — Consultar emite o texto escrito', () => {
    // Arrange
    const ecra = fixture.nativeElement as HTMLElement;
    const pedida = vi.fn();
    component.consultar.subscribe(pedida);
    const caixa = ecra.querySelector<HTMLInputElement>('[data-testid="teste-pesquisa"]')!;
    caixa.value = 'CaIxA';
    caixa.dispatchEvent(new Event('input'));

    // Act
    ecra.querySelector<HTMLButtonElement>('[data-testid="teste-consultar"]')!.click();

    // Assert
    expect(pedida).toHaveBeenCalledExactlyOnceWith('CaIxA');
  });
});
