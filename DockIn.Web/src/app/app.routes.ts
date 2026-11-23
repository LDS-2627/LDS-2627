import { Routes } from '@angular/router';
import { perfilGuard } from './core/perfil-guard';
import { rotaDeEntrada } from './core/rota-inicial';
import { ShellComponent } from './layout/shell/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'DockIn — Iniciar sessão',
    loadComponent: () => import('./features/login/login').then((m) => m.Login),
  },
  {
    path: '',
    component: ShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: rotaDeEntrada },
      {
        path: 'administrador/utilizadores',
        canActivate: [perfilGuard],
        data: { perfis: ['Administrador'] },
        title: 'DockIn — Gestão de utilizadores',
        loadComponent: () =>
          import('./features/administrador/utilizadores/utilizadores').then((m) => m.Utilizadores),
      },
      {
        path: 'administrador',
        canActivate: [perfilGuard],
        data: { perfis: ['Administrador'] },
        children: [
          {
            path: 'armazens',
            title: 'Armazéns e localizações',
            loadComponent: () =>
              import('./features/administrador/armazens/armazens').then((m) => m.Armazens),
          },
          {
            path: 'artigos',
            title: 'Catálogo de artigos',
            loadComponent: () =>
              import('./features/administrador/catalogo/catalogo').then((m) => m.Catalogo),
          },
        ],
      },
      {
        path: 'gestor',
        canActivate: [perfilGuard],
        data: { perfis: ['GestorStock'] },
        children: [
          {
            path: '',
            title: 'DockIn — Gestor de Stock',
            loadComponent: () =>
              import('./features/gestor/inicio-gestor/inicio-gestor').then((m) => m.InicioGestor),
          },
          {
            path: 'existencias',
            title: 'Existências',
            loadComponent: () =>
              import('./features/gestor/existencias/existencias').then((m) => m.Existencias),
          },
          {
            path: 'artigos',
            title: 'Pesquisa Artigos',
            loadComponent: () => import('./features/gestor/artigos/artigos').then((m) => m.Artigos),
          },
          {
            path: 'alertas-validade',
            title: 'Alertas de validade',
            loadComponent: () =>
              import('./features/gestor/alertas-validade/alertas-validade').then(
                (m) => m.AlertasValidade,
              ),
          },
          {
            path: 'alertas-stock-baixo',
            title: 'Alertas de stock baixo',
            loadComponent: () =>
              import('./features/gestor/alertas-stock-baixo/alertas-stock-baixo').then(
                (m) => m.AlertasStockBaixo,
              ),
          },
        ],
      },
      {
        path: 'licitador',
        canActivate: [perfilGuard],
        data: { perfis: ['Licitador'] },
        title: 'DockIn — Licitador',
        loadComponent: () =>
          import('./features/licitador/inicio-licitador/inicio-licitador').then(
            (m) => m.InicioLicitador,
          ),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
