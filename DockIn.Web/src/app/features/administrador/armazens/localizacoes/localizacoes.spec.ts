import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazem } from '../../../../models/armazem';
import { ErroApi } from '../../../../models/erro-api';
import { Localizacao } from '../../../../models/localizacao';
import { Pagina } from '../../../../models/tipos-api';
import { LocalizacaoService } from '../../../../services/localizacao';
import { Localizacoes } from './localizacoes';

const armazem: Armazem = { id: '9007199254740993', nome: 'A-01', descricao: null, ativo: true };

function localizacao(dados: Partial<Localizacao> = {}): Localizacao {
  return {
    localizacaoId: '1',
    armazemId: armazem.id,
    codigo: 'REC-01',
    tipo: 'Entrada',
    ativo: true,
    ...dados,
  };
}

function pagina(
  itens: Localizacao[],
  total = String(itens.length),
  numeroPagina = 1,
): Pagina<Localizacao> {
  return { itens, numeroPagina, tamanhoPagina: 10, total };
}

describe('TC-UT-WEB-ARM — Localizacoes (lista dentro de W-ADM-03)', () => {
  let fixture: ComponentFixture<Localizacoes>;
  let ecra: HTMLElement;
  let service: { listarLocalizacoes: ReturnType<typeof vi.fn> };

  async function abrir(primeiraPagina = pagina([localizacao()])): Promise<void> {
    service.listarLocalizacoes.mockResolvedValue(primeiraPagina);
    fixture = TestBed.createComponent(Localizacoes);
    fixture.componentRef.setInput('armazem', armazem);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  beforeEach(async () => {
    service = { listarLocalizacoes: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Localizacoes],
      providers: [{ provide: LocalizacaoService, useValue: service }],
    }).compileComponents();
  });

  it('pede a primeira página das localizações do armazém, com o ID em texto', async () => {
    // Act
    await abrir();

    // Assert
    expect(service.listarLocalizacoes).toHaveBeenCalledWith({
      numeroPagina: 1,
      tamanhoPagina: 10,
      armazemId: '9007199254740993',
    });
    expect(ecra.querySelector('[data-testid="localizacoes-titulo"]')?.textContent).toContain(
      'Localizações do armazém A-01',
    );
  });

  it('mostra código, tipo e estado e identifica a localização inativa', async () => {
    // Arrange + Act
    await abrir(
      pagina([
        localizacao({ localizacaoId: '1', codigo: 'REC-01', tipo: 'Entrada', ativo: true }),
        localizacao({ localizacaoId: '2', codigo: 'COR-01', tipo: 'Armazenamento', ativo: false }),
      ]),
    );

    // Assert
    const inativa = ecra.querySelector('[data-testid="localizacao-2"]')!;
    expect(inativa.textContent).toContain('COR-01');
    expect(inativa.textContent).toContain('Armazenamento');
    expect(inativa.querySelector('[data-testid="localizacao-estado"]')?.textContent).toContain(
      'Inativa',
    );
    expect(ecra.querySelector('[data-testid="localizacao-1"]')?.textContent).toContain('Ativa');
  });

  it('mostra a mensagem de armazém sem localizações', async () => {
    // Act
    await abrir(pagina([]));

    // Assert
    expect(ecra.querySelector('[data-testid="localizacoes-sem-resultados"]')).not.toBeNull();
    expect(ecra.querySelector('[data-testid="localizacoes-tabela"]')).toBeNull();
  });

  it('passa para a página seguinte do mesmo armazém', async () => {
    // Arrange
    await abrir(pagina([localizacao()], '25'));

    // Act
    ecra.querySelector<HTMLElement>('[data-testid="localizacoes-pagina-seguinte"]')!.click();
    await fixture.whenStable();

    // Assert
    expect(service.listarLocalizacoes).toHaveBeenLastCalledWith({
      numeroPagina: 2,
      tamanhoPagina: 10,
      armazemId: '9007199254740993',
    });
  });

  it('mostra o erro da API sem tabela', async () => {
    // Arrange
    service.listarLocalizacoes.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Não tem permissão para esta operação.'),
    );
    fixture = TestBed.createComponent(Localizacoes);
    fixture.componentRef.setInput('armazem', armazem);
    ecra = fixture.nativeElement as HTMLElement;

    // Act
    await fixture.whenStable();

    // Assert
    expect(ecra.textContent).toContain('Não tem permissão para esta operação.');
    expect(ecra.querySelector('[data-testid="localizacoes-tabela"]')).toBeNull();
  });

  it('avisa quem o abriu quando se carrega em Fechar', async () => {
    // Arrange
    await abrir();
    const fechado = vi.fn();
    fixture.componentInstance.fechado.subscribe(fechado);

    // Act
    ecra.querySelector<HTMLElement>('[data-testid="localizacoes-fechar"]')!.click();

    // Assert
    expect(fechado).toHaveBeenCalledTimes(1);
  });
});
