import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AlertaValidade, PaginaValidades } from '../../../models/alertas';
import { ErroApi } from '../../../models/erro-api';
import { AlertasService } from '../../../services/alertas';
import { AlertasValidade } from './alertas-validade';

function alerta(dados: Partial<AlertaValidade> = {}): AlertaValidade {
  return {
    loteId: '9007199254740993',
    artigoId: '4',
    nomeArtigo: 'Iogurte',
    referenciaLote: 'L-PROXIMO',
    validade: '2026-12-23',
    armazemId: '2',
    localizacaoId: '7',
    codigoLocalizacao: 'A01',
    unidade: 'Litro',
    quantidade: '2.500',
    expirado: false,
    ...dados,
  };
}

const EXPIRADO = alerta({
  loteId: '5',
  referenciaLote: 'L-EXPIRADO',
  validade: '2026-11-22',
  expirado: true,
});

function pagina(itens: AlertaValidade[], total = String(itens.length)): PaginaValidades {
  return {
    itens,
    numeroPagina: 1,
    tamanhoPagina: 10,
    total,
    dataReferencia: '2026-11-23',
    antecedenciaDias: 30,
  };
}

describe('AlertasValidade', () => {
  let component: AlertasValidade;
  let fixture: ComponentFixture<AlertasValidade>;
  let service: { consultarValidades: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = { consultarValidades: vi.fn().mockResolvedValue(pagina([alerta()])) };
    await TestBed.configureTestingModule({
      imports: [AlertasValidade],
      providers: [{ provide: AlertasService, useValue: service }],
    }).compileComponents();
  });

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(AlertasValidade);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  function elemento<T extends HTMLElement>(testId: string): T | null {
    return (fixture.nativeElement as HTMLElement).querySelector<T>(`[data-testid="${testId}"]`);
  }

  it('should create', async () => {
    await abrir();
    expect(component).toBeTruthy();
  });

  it('TC-UT-WEB-STK-016 — separa os lotes expirados dos que expiram em breve', async () => {
    // Arrange
    service.consultarValidades.mockResolvedValue(pagina([EXPIRADO, alerta()]));

    // Act
    await abrir();

    // Assert
    expect(elemento('alertas-validade-expirados')!.textContent).toContain('L-EXPIRADO');
    expect(elemento('alertas-validade-expirados')!.textContent).not.toContain('L-PROXIMO');
    expect(elemento('alertas-validade-proximos')!.textContent).toContain('L-PROXIMO');
    expect(elemento('alertas-validade-proximos')!.textContent).not.toContain('L-EXPIRADO');
  });

  it.each(['Iogurte', 'L-PROXIMO', '2026-12-23', 'A01', '2.500 Litro'])(
    'TC-UT-WEB-STK-017 — mostra "%s" sem alterar o valor recebido',
    async (valor) => {
      // Arrange — alerta devolvido por omissão

      // Act
      await abrir();

      // Assert
      expect(elemento('alertas-validade-proximos')!.textContent).toContain(valor);
    },
  );

  it('TC-UT-WEB-STK-018 — apresenta a política do servidor e omite a secção vazia', async () => {
    // Arrange — alerta não expirado devolvido por omissão

    // Act
    await abrir();

    // Assert
    expect(elemento('alertas-validade-referencia')!.textContent).toContain('2026-11-23');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('próximos 30 dias');
    expect(elemento('alertas-validade-expirados')).toBeNull();
  });

  it('TC-UT-WEB-STK-019 — sem alertas mostra a indicação de ausência', async () => {
    // Arrange
    service.consultarValidades.mockResolvedValue(pagina([]));

    // Act
    await abrir();

    // Assert
    expect(elemento('alertas-validade-sem-resultados')).not.toBeNull();
    expect(elemento('mensagem-erro')).toBeNull();
  });

  it('TC-UT-WEB-STK-020 — Consultar pesquisa o texto escrito', async () => {
    // Arrange
    await abrir();
    const caixa = elemento<HTMLInputElement>('alertas-validade-pesquisa')!;
    caixa.value = ' IoGurte ';
    caixa.dispatchEvent(new Event('input'));

    // Act
    elemento('alertas-validade-consultar')!.click();

    // Assert
    expect(service.consultarValidades).toHaveBeenLastCalledWith(1, 10, 'IoGurte');
  });

  it('TC-UT-WEB-STK-021 — Seguinte pede a página seguinte à API', async () => {
    // Arrange
    service.consultarValidades.mockResolvedValue(pagina([alerta()], '11'));
    await abrir();

    // Act
    elemento('alertas-validade-pagina-seguinte')!.click();

    // Assert
    expect(service.consultarValidades).toHaveBeenLastCalledWith(2, 10, '');
  });

  it('TC-UT-WEB-ERR-001 — apresenta a recusa da API sem mostrar alertas', async () => {
    // Arrange
    service.consultarValidades.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.'),
    );

    // Act
    await abrir();

    // Assert
    expect(elemento('mensagem-erro')!.textContent).toContain('Sem permissão.');
    expect(elemento('alertas-validade-estado-pagina')).toBeNull();
  });
});
