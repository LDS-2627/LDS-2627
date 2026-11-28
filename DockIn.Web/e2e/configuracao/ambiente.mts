// Ambiente dos testes de sistema: endereços, contas de teste e credenciais.
//
// As contas são sempre as mesmas (criadas pelo seed quando não existem). As palavras-passe não
// ficam no repositório: lêem-se de variáveis de ambiente ou do .env da raiz do projeto
// (ver .env.example). O Administrador é o BootstrapAdmin do .env do backend.
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

function carregarFicheiro(caminhoRelativo: string): void {
  const caminho = fileURLToPath(new URL(caminhoRelativo, import.meta.url));
  if (existsSync(caminho)) {
    process.loadEnvFile(caminho);
  }
}

carregarFicheiro('../../../.env');

function semBarraFinal(endereco: string): string {
  return endereco.replace(/\/+$/, '');
}

export const BASE_WEB = semBarraFinal(process.env['E2E_BASE_WEB'] ?? 'http://localhost:4200');
export const BASE_API = semBarraFinal(process.env['E2E_BASE_API'] ?? 'http://localhost:5000');

export type PerfilTeste = 'administrador' | 'gestor' | 'operador' | 'licitador' | 'outroLicitador';

// Por omissão, os emails da pipeline. Cada um pode ser trocado por variável de ambiente, para usar
// contas que já existem numa base de dados local com outra palavra-passe.
export const CONTAS = {
  gestor: process.env['E2E_EMAIL_GESTOR'] || 'gestor@gmail.com',
  operador: process.env['E2E_EMAIL_OPERADOR'] || 'operador@gmail.com',
  licitador: process.env['E2E_EMAIL_LICITADOR'] || 'licitador@gmail.com',
  // Segundo Licitador: isolamento das propostas entre licitadores (plano de testes Web, secção 6).
  outroLicitador: process.env['E2E_EMAIL_OUTRO_LICITADOR'] || 'licitador2@gmail.com',
};

function variavel(nomes: string[]): string {
  for (const nome of nomes) {
    const valor = process.env[nome];

    if (valor) {
      return valor;
    }
  }

  throw new Error(`Falta definir ${nomes.join(' ou ')} no terminal`);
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
