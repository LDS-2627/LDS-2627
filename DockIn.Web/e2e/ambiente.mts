// Ambiente dos testes de sistema: endereços, contas de teste e credenciais.
//
// As contas são sempre as mesmas (criadas pelo seed quando não existem). As palavras-passe não
// ficam no repositório: lêem-se de variáveis de ambiente ou do ficheiro local e2e/.env
// (ver e2e/.env.exemplo). O Administrador é o BootstrapAdmin do .env do backend.
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

function carregarFicheiro(caminhoRelativo: string): void {
  const caminho = fileURLToPath(new URL(caminhoRelativo, import.meta.url));
  if (existsSync(caminho)) {
    // Não substitui variáveis já definidas no terminal.
    process.loadEnvFile(caminho);
  }
}

carregarFicheiro('./.env'); // DockIn.Web/e2e/.env (local, fora do git)
carregarFicheiro('../../.env'); // .env da raiz do repositório (BootstrapAdmin do backend)

function semBarraFinal(endereco: string): string {
  return endereco.replace(/\/+$/, '');
}

export const BASE_WEB = semBarraFinal(process.env['E2E_BASE_URL'] ?? 'http://localhost:4200');
export const BASE_API = semBarraFinal(process.env['DOCKIN_API_URL'] ?? 'http://localhost:5000');

export type PerfilTeste = 'administrador' | 'gestor' | 'operador' | 'licitador';

export const CONTAS = {
  gestor: 'gestor@gmail.com',
  operador: 'operador@gmail.com',
  licitador: 'licitador@gmail.com',
};

function variavel(nomes: string[]): string {
  for (const nome of nomes) {
    const valor = process.env[nome];
    if (valor) {
      return valor;
    }
  }
  throw new Error(`Falta definir ${nomes.join(' ou ')} (no terminal ou em DockIn.Web/e2e/.env).`);
}

export function credenciais(perfil: PerfilTeste): { email: string; palavraPasse: string } {
  if (perfil === 'administrador') {
    return {
      email: variavel(['E2E_ADMIN_EMAIL', 'BootstrapAdmin__Email']),
      palavraPasse: variavel(['E2E_ADMIN_PALAVRA_PASSE', 'BootstrapAdmin__PalavraPasse']),
    };
  }

  return { email: CONTAS[perfil], palavraPasse: variavel(['E2E_PALAVRA_PASSE']) };
}
