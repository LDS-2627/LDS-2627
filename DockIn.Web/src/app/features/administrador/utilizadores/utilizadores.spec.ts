import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ContaUtilizador } from '../../../models/conta-utilizador';
import { ErroApi } from '../../../models/erro-api';
import { AuthService } from '../../../services/auth';
import { UtilizadoresService } from '../../../services/utilizadores';
import { Utilizadores } from './utilizadores';

const CONTA: ContaUtilizador = {
  id: '9223372036854775807',
  nome: 'Ana',
  email: 'ana@example.test',
  perfil: 'Operador',
  ativo: true,
};
const pagina = (itens = [CONTA], numeroPagina = 1, total = '1') => ({
  itens,
  numeroPagina,
  tamanhoPagina: 10,
  total,
});

describe('Gestão de utilizadores — F001', () => {
  let fixture: ComponentFixture<Utilizadores>;
  let ecra: HTMLElement;
  let service: Record<
    'listar' | 'obter' | 'criar' | 'editar' | 'alterarPerfil' | 'alterarEstado',
    ReturnType<typeof vi.fn>
  >;
  const atual = signal({ ...CONTA, id: '1', perfil: 'Administrador' });
  const terminarSessaoLocal = vi.fn();
  let navegar: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    atual.set({ ...CONTA, id: '1', perfil: 'Administrador' });
    terminarSessaoLocal.mockClear();
    service = {
      listar: vi.fn().mockResolvedValue(pagina()),
      obter: vi.fn().mockResolvedValue(CONTA),
      criar: vi.fn().mockResolvedValue(CONTA),
      editar: vi.fn().mockResolvedValue(CONTA),
      alterarPerfil: vi.fn().mockResolvedValue({ ...CONTA, perfil: 'GestorStock' }),
      alterarEstado: vi.fn().mockResolvedValue({ ...CONTA, ativo: false }),
    };
    await TestBed.configureTestingModule({
      imports: [Utilizadores],
      providers: [
        provideRouter([]),
        { provide: UtilizadoresService, useValue: service },
        { provide: AuthService, useValue: { utilizador: atual, terminarSessaoLocal } },
      ],
    }).compileComponents();
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(Utilizadores);
    ecra = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  function elemento<T extends HTMLElement = HTMLElement>(id: string): T {
    return ecra.querySelector<T>(`[data-testid="utilizadores-${id}"]`)!;
  }
  async function clicar(id: string) {
    elemento(id).click();
    await fixture.whenStable();
  }
  async function preencher(id: string, valor: string) {
    const campo = elemento<HTMLInputElement | HTMLSelectElement>(id);
    campo.value = valor;
    campo.dispatchEvent(new Event(campo.tagName === 'SELECT' ? 'change' : 'input'));
    await fixture.whenStable();
  }
  async function abrir() {
    await clicar(`abrir-${CONTA.id}`);
  }
  async function criar() {
    await clicar('novo');
    await preencher('nome', ' Ana ');
    await preencher('email', 'ana@example.test');
    await preencher('palavra-passe', 'segredo-de-teste');
  }

  it('TC-UT-WEB-UTI-001 — consulta a conta sem apresentar credenciais e inclui os quatro perfis', async () => {
    // Arrange — a lista inicial contém a conta de teste.

    // Act
    await abrir();
    // Assert
    expect(service.obter).toHaveBeenCalledWith(CONTA.id);
    expect(elemento<HTMLSelectElement>('perfil').options.length).toBe(4);
    expect(elemento<HTMLSelectElement>('perfil').multiple).toBe(false);
    expect(ecra.querySelector('input[type="password"]')).toBeNull();
    expect(ecra.textContent).not.toContain('hash');
  });

  it('TC-UT-WEB-UTI-002 — rejeita campos inválidos sem chamar a API', async () => {
    // Arrange
    await clicar('novo');
    await preencher('nome', '   ');
    await preencher('email', 'invalido');
    // Act
    await clicar('guardar');
    // Assert
    expect(service.criar).not.toHaveBeenCalled();
    expect(ecra.querySelector('[role="alert"]')!.textContent).toContain('Preencha');
  });

  it('TC-UT-WEB-UTI-003 — cria uma conta com um perfil e elimina a palavra-passe do formulário', async () => {
    // Arrange
    await criar();
    // Act
    await clicar('guardar');
    // Assert
    expect(service.criar).toHaveBeenCalledWith({
      nome: 'Ana',
      email: 'ana@example.test',
      palavraPasse: 'segredo-de-teste',
      perfil: 'Operador',
    });
    expect(elemento('sucesso').textContent).toContain('criado');
    expect(ecra.querySelector('input[type="password"]')).toBeNull();
    expect(ecra.innerHTML).not.toContain('segredo-de-teste');
  });

  it('TC-UT-WEB-UTI-004 — apresenta email duplicado e limpa a palavra-passe sem criar sucesso', async () => {
    // Arrange
    service.criar.mockRejectedValue(
      new ErroApi(409, 'CONFLITO', 'Já existe um utilizador com este email.'),
    );
    await criar();
    // Act
    await clicar('guardar');
    // Assert
    expect(ecra.querySelector('[role="alert"]')!.textContent).toContain(
      'Já existe um utilizador com este email.',
    );
    expect(elemento<HTMLInputElement>('palavra-passe').value).toBe('');
    expect(elemento('sucesso')).toBeNull();
  });

  it('TC-UT-WEB-UTI-005 — atualiza dados sem enviar palavra-passe nem alterar o perfil', async () => {
    // Arrange
    service.editar.mockResolvedValue({ ...CONTA, nome: 'Ana Maria' });
    await abrir();
    await preencher('nome', 'Ana Maria');
    // Act
    await clicar('guardar');
    // Assert
    expect(service.editar).toHaveBeenCalledWith(CONTA.id, {
      nome: 'Ana Maria',
      email: CONTA.email,
    });
    expect(service.alterarPerfil).not.toHaveBeenCalled();
  });

  it('TC-UT-WEB-UTI-006 — substitui o perfil ao guardar a alteração', async () => {
    // Arrange
    await abrir();
    await preencher('perfil', 'GestorStock');
    // Act
    await clicar('guardar-perfil');
    // Assert
    expect(service.alterarPerfil).toHaveBeenCalledWith(CONTA.id, 'GestorStock');
    expect(elemento('perfil-atual').textContent).toContain('Gestor de Stock');
  });

  it('TC-UT-WEB-UTI-007 — cancela a desativação sem alterar a conta', async () => {
    // Arrange
    await abrir();
    await clicar('alterar-estado');
    // Act
    await clicar('cancelar-estado');
    // Assert
    expect(service.alterarEstado).not.toHaveBeenCalled();
    expect(elemento('estado-atual').textContent).toBe('Ativo');
  });

  it('TC-UT-WEB-UTI-008 — confirma a desativação e conserva o registo', async () => {
    // Arrange
    await abrir();
    await clicar('alterar-estado');
    // Act
    await clicar('confirmar-estado');
    // Assert
    expect(service.alterarEstado).toHaveBeenCalledWith(CONTA.id, false);
    expect(elemento('estado-atual').textContent).toBe('Inativo');
    expect(elemento<HTMLInputElement>('email').value).toBe(CONTA.email);
  });

  it('TC-UT-WEB-UTI-009 — reativa uma conta inativa', async () => {
    // Arrange
    service.obter.mockResolvedValue({ ...CONTA, ativo: false });
    service.alterarEstado.mockResolvedValue(CONTA);
    await abrir();
    await clicar('alterar-estado');
    // Act
    await clicar('confirmar-estado');
    // Assert
    expect(service.alterarEstado).toHaveBeenLastCalledWith(CONTA.id, true);
    expect(elemento('estado-atual').textContent).toBe('Ativo');
  });

  it('TC-UT-WEB-UTI-010 — uma falha de alteração conserva o estado e a mensagem da API', async () => {
    // Arrange
    service.alterarEstado.mockRejectedValue(new ErroApi(403, 'ACESSO_NEGADO', 'Sem permissão.'));
    await abrir();
    await clicar('alterar-estado');
    // Act
    await clicar('confirmar-estado');
    // Assert
    expect(elemento('estado-atual').textContent).toBe('Ativo');
    expect(ecra.querySelector('[role="alert"]')!.textContent).toContain('Sem permissão.');
  });

  it('TC-UT-WEB-UTI-011 — preserva os filtros aplicados ao mudar de página', async () => {
    // Arrange
    service.listar.mockResolvedValue(pagina([CONTA], 1, '11'));
    await preencher('pesquisa', ' Ana ');
    await preencher('filtro-estado', 'inativo');
    await clicar('consultar');
    await preencher('pesquisa', 'Outro');
    // Act
    await clicar('seguinte');
    // Assert
    expect(service.listar).toHaveBeenLastCalledWith(2, 10, 'Ana', false);
  });

  it('TC-UT-WEB-UTI-012 — apresenta o estado vazio quando a consulta não devolve contas', async () => {
    // Arrange
    service.listar.mockResolvedValue(pagina([]));
    // Act
    await clicar('consultar');
    // Assert
    expect(elemento('vazio')).not.toBeNull();
    expect(ecra.querySelector('[role="alert"]')).toBeNull();
  });

  it('TC-UT-WEB-UTI-013 — apresenta a falha de consulta sem a confundir com uma lista vazia', async () => {
    // Arrange
    service.listar.mockRejectedValue(new ErroApi(0, 'SEM_LIGACAO', 'Sem ligação.'));
    // Act
    await clicar('consultar');
    // Assert
    expect(elemento('vazio')).toBeNull();
    expect(elemento('tabela')).toBeNull();
    expect(ecra.querySelector('[role="alert"]')!.textContent).toContain('Sem ligação.');
  });

  it('TC-UT-WEB-UTI-014 — recupera a lista ao repetir uma consulta que falhou', async () => {
    // Arrange
    service.listar.mockRejectedValue(new ErroApi(0, 'SEM_LIGACAO', 'Sem ligação.'));
    await clicar('consultar');
    service.listar.mockResolvedValue(pagina());
    // Act
    await clicar('consultar');
    // Assert
    expect(elemento('tabela')).not.toBeNull();
    expect(ecra.querySelector('[role="alert"]')).toBeNull();
  });

  it('TC-UT-WEB-UTI-015 — não duplica pedidos enquanto a gravação está em curso', async () => {
    // Arrange — existe uma gravação pendente.
    let concluir!: (conta: ContaUtilizador) => void;
    service.criar.mockReturnValue(
      new Promise<ContaUtilizador>((resolve) => {
        concluir = resolve;
      }),
    );
    await criar();
    await clicar('guardar');
    // Act — nova tentativa enquanto o primeiro pedido está pendente.
    await clicar('guardar');
    // Assert
    expect(service.criar).toHaveBeenCalledTimes(1);
    concluir(CONTA);
    await fixture.whenStable();
  });

  it('TC-UT-WEB-UTI-016 — termina a sessão quando o administrador desativa a própria conta', async () => {
    // Arrange
    atual.set({ ...CONTA, perfil: 'Administrador' });
    await abrir();
    await clicar('alterar-estado');
    // Act
    await clicar('confirmar-estado');
    // Assert
    expect(terminarSessaoLocal).toHaveBeenCalledWith('revogada');
    expect(navegar).toHaveBeenCalledWith('/login');
  });

  it('TC-UT-WEB-UTI-017 — oculta a palavra-passe durante o preenchimento da criação', async () => {
    // Arrange — o ecrã apresenta a lista inicial.
    // Act
    await criar();
    // Assert
    expect(elemento<HTMLInputElement>('palavra-passe').type).toBe('password');
  });

  it('TC-UT-WEB-UTI-018 — selecionar um perfil não o guarda automaticamente', async () => {
    // Arrange
    await abrir();
    // Act
    await preencher('perfil', 'GestorStock');
    // Assert
    expect(service.alterarPerfil).not.toHaveBeenCalled();
    expect(elemento('perfil-atual').textContent).toContain('Operador');
  });

  it('TC-UT-WEB-UTI-019 — aplica a pesquisa normalizada e o filtro de contas inativas', async () => {
    // Arrange
    await preencher('pesquisa', ' Ana ');
    await preencher('filtro-estado', 'inativo');
    // Act
    await clicar('consultar');
    // Assert
    expect(service.listar).toHaveBeenLastCalledWith(1, 10, 'Ana', false);
  });
});
