import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ErroApi } from '../../../models/erro-api';
import { LicitacaoAberta, MinhaProposta } from '../../../models/participacao-licitacoes';
import { ParticipacaoLicitacoesService } from '../../../services/participacao-licitacoes';
import { RELOGIO } from '../../../shared/relogio';
import { ApresentarProposta } from './apresentar-proposta';

// Dados sintéticos. O ID 9007199254740993 perde precisão se for convertido para number.
const ID_GRANDE = '9007199254740993';

const licitacao: LicitacaoAberta = {
  id: ID_GRANDE,
  artigoId: '5',
  nomeArtigo: 'Caixa arquivo',
  unidade: 'Unidade',
  quantidadePretendida: '20',
  prazoSubmissao: '2026-12-10T18:00:00Z',
  estado: 'Aberto',
};

const proposta: MinhaProposta = {
  id: '310',
  licitacaoId: ID_GRANDE,
  licitadorId: '7',
  valorTotal: '240.50',
  prazoEntregaDias: 15,
  dataSubmissao: '2026-12-01T10:00:00Z',
  selecionada: false,
};

describe('TC-UT-WEB-LIC-107 — Apresentar proposta (W-LIC-03)', () => {
  let fixture: ComponentFixture<ApresentarProposta>;
  let ecra: HTMLElement;
  let servico: {
    obterAberta: ReturnType<typeof vi.fn>;
    submeterProposta: ReturnType<typeof vi.fn>;
  };
  const relogioOriginal = RELOGIO.agora;

  function elemento<T extends HTMLElement = HTMLElement>(id: string): T | null {
    return ecra.querySelector<T>(`[data-testid="proposta-${id}"]`);
  }

  function formularioDesativado(): boolean {
    return ecra.querySelector('fieldset')?.disabled ?? true;
  }

  async function abrir(): Promise<void> {
    fixture = TestBed.createComponent(ApresentarProposta);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function preencher(id: string, valor: string): Promise<void> {
    const campo = elemento<HTMLInputElement>(id)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submeter(valor = '240,50', prazo = '15'): Promise<void> {
    await preencher('valor', valor);
    await preencher('prazo', prazo);
    elemento('submeter')!.click();
    await fixture.whenStable();
  }

  beforeEach(async () => {
    servico = { obterAberta: vi.fn().mockResolvedValue(licitacao), submeterProposta: vi.fn() };
    RELOGIO.agora = () => new Date('2026-12-01T10:00:00Z');
    await TestBed.configureTestingModule({
      imports: [ApresentarProposta],
      providers: [
        provideRouter([]),
        { provide: ParticipacaoLicitacoesService, useValue: servico },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: ID_GRANDE }) } },
        },
      ],
    }).compileComponents();
  });

  afterEach(() => {
    RELOGIO.agora = relogioOriginal;
  });

  it('mostra a licitação a que a proposta responde e ativa o formulário', async () => {
    // Act
    await abrir();

    // Assert
    expect(servico.obterAberta).toHaveBeenCalledWith(ID_GRANDE);
    expect(elemento('licitacao')?.textContent).toContain(`Licitação ${ID_GRANDE} • Caixa arquivo`);
    expect(formularioDesativado()).toBe(false);
  });

  it('não submete e mostra os erros dos campos quando estão vazios', async () => {
    // Arrange
    await abrir();

    // Act
    await submeter('', '');

    // Assert
    expect(servico.submeterProposta).not.toHaveBeenCalled();
    expect(elemento('valor-erro')?.textContent).toContain('Indique o valor total proposto.');
    expect(elemento('prazo-erro')?.textContent).toContain('Indique o prazo de entrega.');
  });

  it('não submete um valor com mais de 2 casas decimais', async () => {
    // Arrange
    await abrir();

    // Act
    await submeter('240.505', '15');

    // Assert
    expect(servico.submeterProposta).not.toHaveBeenCalled();
    expect(elemento('valor-erro')?.textContent).toContain('até 2 casas decimais');
  });

  it('submete uma única vez com o valor em texto e mostra a proposta confirmada pela API', async () => {
    // Arrange
    servico.submeterProposta.mockResolvedValue(proposta);
    await abrir();

    // Act
    await submeter(' 240,50 ', '15');

    // Assert
    expect(servico.submeterProposta).toHaveBeenCalledTimes(1);
    expect(servico.submeterProposta).toHaveBeenCalledWith(ID_GRANDE, {
      valorTotal: '240.50',
      prazoEntregaDias: 15,
    });
    expect(elemento('sucesso')?.textContent).toContain('Valor total: € 240,50');
    expect(elemento('ver-minhas')?.getAttribute('href')).toBe('/licitador/propostas');
    expect(ecra.querySelector('form')).toBeNull();
  });

  it('desativa o formulário enquanto a submissão está em curso', async () => {
    // Arrange
    let responder: (valor: MinhaProposta) => void = () => undefined;
    servico.submeterProposta.mockReturnValue(
      new Promise<MinhaProposta>((resolver) => (responder = resolver)),
    );
    await abrir();

    // Act
    await preencher('valor', '240.50');
    await preencher('prazo', '15');
    elemento('submeter')!.click();
    fixture.detectChanges();

    // Assert
    expect(formularioDesativado()).toBe(true);
    expect(elemento('submeter')?.textContent?.trim()).toBe('A submeter…');
    responder(proposta);
    await fixture.whenStable();
  });

  it.each([
    ['PRAZO_TERMINADO', 'O prazo de submissão terminou.'],
    ['LICITACAO_ENCERRADA', 'A licitação foi encerrada.'],
  ])('bloqueia o formulário quando a API responde 409 %s', async (codigo, mensagem) => {
    // Arrange
    servico.submeterProposta.mockRejectedValue(new ErroApi(409, codigo, 'Conflito.'));
    await abrir();

    // Act
    await submeter();

    // Assert
    expect(elemento('bloqueio')?.textContent).toContain(mensagem);
    expect(formularioDesativado()).toBe(true);
  });

  it('não reenvia e pede para consultar as propostas quando a resposta se perde', async () => {
    // Arrange
    servico.submeterProposta.mockRejectedValue(
      new ErroApi(0, 'SEM_LIGACAO', 'Não foi possível contactar o servidor.'),
    );
    await abrir();

    // Act
    await submeter();

    // Assert
    expect(servico.submeterProposta).toHaveBeenCalledTimes(1);
    expect(elemento('bloqueio')?.textContent).toContain('Consulte as suas propostas');
    expect(formularioDesativado()).toBe(true);
  });

  it('mostra o erro de validação da API e mantém o formulário ativo', async () => {
    // Arrange
    servico.submeterProposta.mockRejectedValue(
      new ErroApi(400, 'PEDIDO_INVALIDO', 'Valor ou prazo de entrega fora dos limites permitidos.'),
    );
    await abrir();

    // Act
    await submeter();

    // Assert
    expect(ecra.querySelector('[data-testid="mensagem-erro"]')?.textContent).toContain(
      'Valor ou prazo de entrega fora dos limites permitidos.',
    );
    expect(formularioDesativado()).toBe(false);
  });

  it('bloqueia a submissão ao abrir uma licitação aberta com o prazo terminado', async () => {
    // Arrange
    RELOGIO.agora = () => new Date('2026-12-10T18:00:00Z');

    // Act
    await abrir();

    // Assert
    expect(elemento('bloqueio')?.textContent).toContain('O prazo de submissão terminou.');
    expect(formularioDesativado()).toBe(true);
  });

  it('não submete quando o prazo termina depois de o ecrã abrir', async () => {
    // Arrange
    await abrir();
    RELOGIO.agora = () => new Date('2026-12-10T18:00:01Z');

    // Act
    await submeter();

    // Assert
    expect(servico.submeterProposta).not.toHaveBeenCalled();
    expect(elemento('bloqueio')?.textContent).toContain('O prazo de submissão terminou.');
  });

  it('informa que a licitação não existe ou foi encerrada quando a consulta devolve 404', async () => {
    // Arrange
    servico.obterAberta.mockRejectedValue(new ErroApi(404, 'NAO_ENCONTRADO', 'Não existe.'));

    // Act
    await abrir();

    // Assert
    expect(elemento('bloqueio')?.textContent).toContain(
      'A licitação não existe ou já foi encerrada.',
    );
    expect(formularioDesativado()).toBe(true);
  });

  it('não oferece forma de editar ou retirar a proposta depois de submetida', async () => {
    // Arrange
    servico.submeterProposta.mockResolvedValue(proposta);
    await abrir();

    // Act
    await submeter();

    // Assert
    expect(ecra.querySelector('input')).toBeNull();
    expect(ecra.textContent).toContain('A proposta já não pode ser alterada nem retirada.');
    expect(ecra.textContent).not.toMatch(/Editar|Retirar/);
  });
});
