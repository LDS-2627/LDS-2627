import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AlertaValidade } from '../../../../models/alertas';
import { TabelaValidades } from './tabela-validades';

const ALERTA: AlertaValidade = {
  loteId: '9007199254740993',
  artigoId: '4',
  nomeArtigo: 'Iogurte',
  referenciaLote: 'L-1',
  validade: '2026-12-23',
  armazemId: '2',
  localizacaoId: '7',
  codigoLocalizacao: 'A01',
  unidade: 'Unidade',
  quantidade: '5.000',
  expirado: false,
};

describe('TabelaValidades', () => {
  let component: TabelaValidades;
  let fixture: ComponentFixture<TabelaValidades>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TabelaValidades],
    }).compileComponents();

    fixture = TestBed.createComponent(TabelaValidades);
    fixture.componentRef.setInput('alertas', [ALERTA]);
    fixture.componentRef.setInput('testId', 'teste');
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('TC-UT-WEB-STK-025 — mostra cada campo do alerta na sua coluna', () => {
    // Arrange
    const tabela = (fixture.nativeElement as HTMLElement).querySelector('[data-testid="teste"]')!;

    // Act
    const celulas = Array.from(tabela.querySelectorAll('tbody td'), (c) => c.textContent!.trim());

    // Assert
    expect(celulas).toEqual(['Iogurte', 'L-1', '2026-12-23', 'A01', '2', '5 Unidade']);
  });
});
