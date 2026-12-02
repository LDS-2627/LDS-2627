import { Instante } from './tipos-api';
import { Utilizador } from './utilizador';

// Corpo de POST /auth/sessoes (contrato da API, secção 2).
// A Web indica sempre a plataforma 'Web'; a API recusa com 403 os perfis sem acesso (Operador).
export interface PedidoSessao {
  email: string;
  palavraPasse: string;
  plataforma: 'Web';
}

// Resposta 200 de POST /auth/sessoes. O token só é guardado em memória
// (modelo de classes do frontend web, secção 2).
export interface RespostaSessao {
  accessToken: string;
  tokenType: string;
  expiraEm: Instante;
  utilizador: Utilizador;
}
