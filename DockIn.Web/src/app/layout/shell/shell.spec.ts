import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Utilizador } from '../../models/utilizador';
import { AuthService } from '../../services/auth';
import { ShellComponent } from './shell';

const GESTOR: Utilizador = {
  id: '7',
  nome: 'Gestor',
  email: 'gestor@dockin.local',
  perfil: 'GestorStock',
  ativo: true,
};

describe('ShellComponent', () => {
  const utilizador = signal<Utilizador | null>(null);
  let auth: {
    utilizador: typeof utilizador;
    autenticado: () => boolean;
    terminarSessao: ReturnType<typeof vi.fn>;
  };
  let navegar: ReturnType<typeof vi.spyOn>;
  let fixture: ComponentFixture<ShellComponent>;
  let pagina: HTMLElement;

  beforeEach(async () => {
    utilizador.set(GESTOR);
    auth = {
      utilizador,
      autenticado: () => utilizador() !== null,
      terminarSessao: vi.fn().mockResolvedValue(undefined),
    };

    await TestBed.configureTestingModule({
      imports: [ShellComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    }).compileComponents();

    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    fixture = TestBed.createComponent(ShellComponent);
    pagina = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  function botao(): HTMLButtonElement | null {
    return pagina.querySelector<HTMLButtonElement>('#terminar-sessao');
  }

  it('com sessão mostra o nome, o perfil e o botão de terminar sessão', () => {
    expect(pagina.textContent).toContain('Gestor de Stock');
    expect(botao()).not.toBeNull();
    expect(navegar).not.toHaveBeenCalled();
  });

  it('o botão pede ao AuthService para terminar a sessão', async () => {
    botao()!.click();
    await fixture.whenStable();

    expect(auth.terminarSessao).toHaveBeenCalledTimes(1);
  });

  it('continua a funcionar se o pedido de fim de sessão falhar', async () => {
    auth.terminarSessao.mockRejectedValue(new Error('Sem ligação'));

    botao()!.click();
    await fixture.whenStable();

    expect(auth.terminarSessao).toHaveBeenCalledTimes(1);
  });

  it('quando a sessão acaba esconde o botão e abre o login', async () => {
    utilizador.set(null);
    await fixture.whenStable();

    expect(botao()).toBeNull();
    expect(navegar).toHaveBeenCalledWith('/login');
  });

  // TC-UT-WEB-ARM: a entrada da gestão de armazéns só aparece ao Administrador (I060).
  it('mostra ao Administrador a entrada Armazéns e localizações', async () => {
    utilizador.set({ ...GESTOR, perfil: 'Administrador' });
    await fixture.whenStable();

    const entrada = pagina.querySelector('[data-testid="menu-administrador-armazens"]');
    expect(entrada?.textContent).toContain('Armazéns e localizações');
  });

  it('não mostra ao Gestor de Stock a entrada Armazéns e localizações', () => {
    expect(pagina.querySelector('[data-testid="menu-administrador-armazens"]')).toBeNull();
  });

  // TC-UT-WEB-ART: a entrada do catálogo de artigos só aparece ao Administrador (I064).
  it('mostra ao Administrador a entrada Catálogo de artigos', async () => {
    utilizador.set({ ...GESTOR, perfil: 'Administrador' });
    await fixture.whenStable();

    const entrada = pagina.querySelector('[data-testid="menu-administrador-artigos"]');
    expect(entrada?.textContent).toContain('Catálogo de artigos');
  });

  it('não mostra ao Gestor de Stock a entrada Catálogo de artigos', () => {
    expect(pagina.querySelector('[data-testid="menu-administrador-artigos"]')).toBeNull();
  });

  it.each(['alertas-validade', 'alertas-stock-baixo'])(
    'TC-UT-WEB-ACC-001 — mostra ao Gestor de Stock a entrada %s',
    (entrada) => {
      // Arrange — sessão de Gestor de Stock

      // Act
      const item = pagina.querySelector(`[data-testid="menu-gestor-${entrada}"]`);

      // Assert
      expect(item).not.toBeNull();
    },
  );

  it.each<{ perfil: Utilizador['perfil']; entrada: string }>([
    { perfil: 'Administrador', entrada: 'alertas-validade' },
    { perfil: 'Administrador', entrada: 'alertas-stock-baixo' },
    { perfil: 'Licitador', entrada: 'alertas-validade' },
    { perfil: 'Licitador', entrada: 'alertas-stock-baixo' },
  ])(
    'TC-UT-WEB-ACC-002 — não mostra ao $perfil a entrada $entrada',
    async ({ perfil, entrada }) => {
      // Arrange
      utilizador.set({ ...GESTOR, perfil });

      // Act
      await fixture.whenStable();

      // Assert
      expect(pagina.querySelector(`[data-testid="menu-gestor-${entrada}"]`)).toBeNull();
    },
  );
});
