import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { ErroApi } from '../../models/erro-api';
import { Utilizador } from '../../models/utilizador';
import { AuthService, MotivoFimSessao } from '../../services/auth';
import { Login } from './login';

const GESTOR: Utilizador = {
  id: '7',
  nome: 'Gestor',
  email: 'gestor@dockin.local',
  perfil: 'GestorStock',
  ativo: true,
};

describe('Login', () => {
  const motivoFimSessao = signal<MotivoFimSessao | null>(null);
  let auth: { iniciarSessao: ReturnType<typeof vi.fn>; motivoFimSessao: typeof motivoFimSessao };
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };
  let fixture: ComponentFixture<Login>;
  let pagina: HTMLElement;

  beforeEach(async () => {
    motivoFimSessao.set(null);
    auth = { iniciarSessao: vi.fn(), motivoFimSessao };
    router = { navigateByUrl: vi.fn().mockResolvedValue(true) };

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    pagina = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  function campo(id: string): HTMLInputElement {
    return pagina.querySelector<HTMLInputElement>(`#${id}`)!;
  }

  function botao(): HTMLButtonElement {
    return pagina.querySelector<HTMLButtonElement>('#entrar')!;
  }

  async function preencher(email: string, palavraPasse: string): Promise<void> {
    campo('email').value = email;
    campo('email').dispatchEvent(new Event('input'));
    campo('palavra-passe').value = palavraPasse;
    campo('palavra-passe').dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submeter(): Promise<void> {
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('começa sem erro, sem aviso e com o botão desativado', () => {
    expect(pagina.querySelector('.alert')).toBeNull();
    expect(botao().disabled).toBe(true);
  });

  it('ativa o botão quando o email e a palavra-passe estão preenchidos', async () => {
    await preencher('gestor@dockin.local', 'Segredo!1');

    expect(botao().disabled).toBe(false);
  });

  it('login válido inicia a sessão e abre a página inicial do perfil', async () => {
    auth.iniciarSessao.mockResolvedValue(GESTOR);
    await preencher(' gestor@dockin.local ', 'Segredo!1');

    await submeter();

    expect(auth.iniciarSessao).toHaveBeenCalledWith('gestor@dockin.local', 'Segredo!1');
    await vi.waitFor(() => expect(router.navigateByUrl).toHaveBeenCalledWith('/gestor'));
  });

  it('credenciais recusadas mostram a mensagem da API e não navegam', async () => {
    auth.iniciarSessao.mockRejectedValue(
      new ErroApi(401, 'NAO_AUTENTICADO', 'Credenciais inválidas.'),
    );
    await preencher('gestor@dockin.local', 'errada');

    await submeter();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(pagina.querySelector('.alert-danger')?.textContent).toContain(
        'Credenciais inválidas.',
      );
    });
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('perfil sem acesso à Web mostra a mensagem da API', async () => {
    auth.iniciarSessao.mockRejectedValue(
      new ErroApi(403, 'ACESSO_NEGADO', 'Perfil sem acesso à plataforma indicada.'),
    );
    await preencher('operador@dockin.local', 'Segredo!1');

    await submeter();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(pagina.querySelector('.alert-danger')?.textContent).toContain(
        'Perfil sem acesso à plataforma indicada.',
      );
    });
  });

  it('explica quando a sessão anterior expirou', async () => {
    motivoFimSessao.set('expirada');
    await fixture.whenStable();

    expect(pagina.querySelector('#aviso-sessao')?.textContent).toContain('A sessão expirou.');
  });
});
