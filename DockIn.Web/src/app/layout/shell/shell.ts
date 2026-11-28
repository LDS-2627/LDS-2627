import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ROTA_LOGIN } from '../../core/rota-inicial';
import { AuthService } from '../../services/auth';
import { Perfil } from '../../models/perfil';

interface ItemMenu {
  rotulo: string;
  rota: string;
}

// Cada funcionalidade acrescenta aqui as suas entradas, só nos perfis autorizados.
const MENU: Record<Perfil, ItemMenu[]> = {
  Administrador: [
    { rotulo: 'Início', rota: '/administrador' },
    { rotulo: 'Utilizadores', rota: '/administrador/utilizadores' },
    { rotulo: 'Armazéns e localizações', rota: '/administrador/armazens' },
    { rotulo: 'Catálogo de artigos', rota: '/administrador/artigos' },
  ],

  GestorStock: [
    { rotulo: 'Início', rota: '/gestor' },
    { rotulo: 'Existências', rota: '/gestor/existencias' },
    { rotulo: 'Artigos', rota: '/gestor/artigos' },
    { rotulo: 'Alertas de validade', rota: '/gestor/alertas-validade' },
    { rotulo: 'Alertas de stock baixo', rota: '/gestor/alertas-stock-baixo' },
    { rotulo: 'Alocação de stock', rota: '/gestor/alocacao' },
    { rotulo: 'Licitações', rota: '/gestor/licitacoes' },
  ],

  Licitador: [
    { rotulo: 'Início', rota: '/licitador' },
    { rotulo: 'Licitações abertas', rota: '/licitador/licitacoes' },
    { rotulo: 'As minhas propostas', rota: '/licitador/propostas' },
  ],
};

const NOME_PERFIL: Record<Perfil, string> = {
  Administrador: 'Administrador',
  GestorStock: 'Gestor de Stock',
  Licitador: 'Licitador',
};

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-shell',
  styleUrl: './shell.scss',
  templateUrl: './shell.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShellComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly utilizador = this.auth.utilizador;
  protected readonly menu = computed(() => {
    const perfil = this.utilizador()?.perfil;
    return perfil ? MENU[perfil] : [];
  });

  protected readonly nomePerfil = computed(() => {
    const perfil = this.utilizador()?.perfil;
    return perfil ? NOME_PERFIL[perfil] : '';
  });

  constructor() {
    // Sempre que deixa de haver sessão (logout, expiração ou revogação), volta ao login.
    effect(() => {
      if (!this.auth.autenticado()) {
        void this.router.navigateByUrl(ROTA_LOGIN);
      }
    });
  }

  protected async terminarSessao(): Promise<void> {
    try {
      await this.auth.terminarSessao();
    } catch {
      // A sessão local termina mesmo que o servidor não responda; não há nada a mostrar aqui.
    }
  }
}
