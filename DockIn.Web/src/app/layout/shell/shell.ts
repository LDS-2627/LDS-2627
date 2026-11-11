import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../services/auth';
import { Perfil } from '../../models/perfil';

interface ItemMenu {
  rotulo: string;
  rota: string;
}

// Cada funcionalidade acrescenta aqui as suas entradas, só nos perfis autorizados.
const MENU: Record<Perfil, ItemMenu[]> = {
  Administrador: [{ rotulo: 'Início', rota: '/administrador' }],
  GestorStock: [{ rotulo: 'Início', rota: '/gestor' }],
  Licitador: [{ rotulo: 'Início', rota: '/licitador' }],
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

  protected readonly utilizador = this.auth.utilizador;
  protected readonly menu = computed(() => {
    const perfil = this.utilizador()?.perfil;
    return perfil ? MENU[perfil] : [];
  });
  protected readonly nomePerfil = computed(() => {
    const perfil = this.utilizador()?.perfil;
    return perfil ? NOME_PERFIL[perfil] : '';
  });

}
