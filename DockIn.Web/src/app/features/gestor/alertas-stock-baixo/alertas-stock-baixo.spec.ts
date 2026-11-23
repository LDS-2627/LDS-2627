import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AlertaStockBaixo } from '../../../models/alertas';
import { ErroApi } from '../../../models/erro-api';
import { Pagina } from '../../../models/tipos-api';
import { AlertasService } from '../../../services/alertas';
import { AlertasStockBaixo } from './alertas-stock-baixo';

function alerta(dados: Partial<AlertaStockBaixo> = {}): AlertaStockBaixo {
  return {
    artigoId: '9007199254740993',
    nomeArtigo: 'Detergente',
    unidade: 'Litro',
    totalDisponivel: '4.999',
    nivelMinimoStock: '5.000',
    ...dados,
  };
}

function pagina(itens: AlertaStockBaixo[], total = String(itens.length)): Pagina<AlertaStockBaixo> {
  return { itens, numeroPagina: 1, tamanhoPagina: 10, total };
}

describe('AlertasStockBaixo', () => {
  let component: AlertasStockBaixo;
  let fixture: ComponentFixture<AlertasStockBaixo>;
  let service: { consultarStockBaixo: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = { consultarStockBaixo: vi.fn().mockResolvedValue(pagina([alerta()])) };
    await TestBed.configureTestingModule({
      imports: [AlertasStockBaixo],
      providers: [{ provide: AlertasService, useValue: service }],
    }).compileComponents();
  });

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(AlertasStockBaixo);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  function elemento(testId: string): HTMLElement | null {
    return (fixture.nativeElement as HTMLElement).querySelector(`[data-testid="${testId}"]`);
  }

  it('should create', async () => {
    await abrir();
    expect(component).toBeTruthy();
  });

  it.each([
    ['Litro', '4.999', '5.000', '4.999', '5.000'],
    ['Unidade', '19.000', '20.000', '19', '20'],
    ['Caixa', '0', '1.000', '0', '1'],
  ])(
    'TC-UT-WEB-STK-022 — em %s, com total %s e mínimo %s, mostra %s e %s',
    async (unidade, totalDisponivel, nivelMinimoStock, total, minimo) => {
      // Arrange
      service.consultarStockBaixo.mockResolvedValue(
        pagina([alerta({ unidade, totalDisponivel, nivelMinimoStock })]),
      );

      // Act
      await abrir();

      // Assert
      const celulas = elemento('alertas-stock-baixo-tabela')!.querySelectorAll('tbody td');
      expect(Array.from(celulas, (c) => c.textContent!.trim())).toEqual([
        'Detergente',
        unidade,
        total,
        minimo,
      ]);
    },
  );

  it('TC-UT-WEB-STK-023 — sem alertas mostra a indicação de ausência', async () => {
    // Arrange
    service.consultarStockBaixo.mockResolvedValue(pagina([]));

    // Act
    await abrir();

    // Assert
    expect(elemento('alertas-stock-baixo-sem-resultados')).not.toBeNull();
    expect(elemento('alertas-stock-baixo-tabela')).toBeNull();
  });

  it('TC-UT-WEB-STK-024 — Seguinte pede a página seguinte à API', async () => {
    // Arrange
    service.consultarStockBaixo.mockResolvedValue(pagina([alerta()], '11'));
    await abrir();

    // Act
    elemento('alertas-stock-baixo-pagina-seguinte')!.click();

    // Assert
    expect(service.consultarStockBaixo).toHaveBeenLastCalledWith(2, 10, '');
  });

  it('TC-UT-WEB-ERR-002 — apresenta a recusa da API sem mostrar alertas', async () => {
    // Arrange
    service.consultarStockBaixo.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.'),
    );

    // Act
    await abrir();

    // Assert
    expect(elemento('mensagem-erro')!.textContent).toContain('Sem permissão.');
    expect(elemento('alertas-stock-baixo-tabela')).toBeNull();
  });
});
