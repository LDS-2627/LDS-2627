import { computed, inject, Service, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PedidoSessao, RespostaSessao } from '../models/sessao';
import { Utilizador } from '../models/utilizador';
import { ApiClient } from './api-client';

// Porque terminou a última sessão: o ecrã de login usa-o para explicar ao utilizador.
export type MotivoFimSessao = 'logout' | 'expirada' | 'revogada';

// Sessão autenticada, só em memória (modelo de classes do frontend web, secção 2):
// recarregar a página obriga a novo login.
// O ApiClient devolve Observables; aqui são convertidos com firstValueFrom para usar async/await.
@Service()
export class AuthService {
  private readonly api = inject(ApiClient);

  private readonly utilizadorAtual = signal<Utilizador | null>(null);
  private readonly motivoFim = signal<MotivoFimSessao | null>(null);
  private token: string | null = null;
  private temporizador: ReturnType<typeof setTimeout> | null = null;

  readonly utilizador = this.utilizadorAtual.asReadonly();
  readonly autenticado = computed(() => this.utilizadorAtual() !== null);
  readonly motivoFimSessao = this.motivoFim.asReadonly();

  get accessToken(): string | null {
    return this.token;
  }

  // Se a API recusar (ex.: 401 credenciais inválidas), a Promise é rejeitada com o ErroApi.
  async iniciarSessao(email: string, palavraPasse: string): Promise<Utilizador> {
    const pedido: PedidoSessao = { email, palavraPasse, plataforma: 'Web' };

    const resposta = await firstValueFrom(this.api.post<RespostaSessao>('auth/sessoes', pedido));
    this.guardar(resposta);
    return resposta.utilizador;
  }

  // Revoga a sessão no servidor (DELETE /auth/sessao). A sessão local termina
  // sempre, mesmo que o pedido falhe; o erro continua a chegar a quem chamou.
  async terminarSessao(): Promise<void> {
    if (!this.token) {
      return;
    }

    try {
      await firstValueFrom(this.api.delete('auth/sessao'), { defaultValue: undefined });
    } finally {
      this.limpar('logout');
    }
  }

  // Usado quando o servidor deixa de aceitar o token (401) ou quando expiraEm passa.
  terminarSessaoLocal(motivo: Exclude<MotivoFimSessao, 'logout'>): void {
    if (this.token) {
      this.limpar(motivo);
    }
  }

  private guardar(resposta: RespostaSessao): void {
    this.cancelarTemporizador();
    this.token = resposta.accessToken;
    this.utilizadorAtual.set(resposta.utilizador);
    this.motivoFim.set(null);

    const restante = Date.parse(resposta.expiraEm) - Date.now();
    if (Number.isNaN(restante) || restante <= 0) {
      this.limpar('expirada');
      return;
    }

    this.temporizador = setTimeout(() => this.terminarSessaoLocal('expirada'), restante);
  }

  private limpar(motivo: MotivoFimSessao): void {
    this.cancelarTemporizador();
    this.token = null;
    this.utilizadorAtual.set(null);
    this.motivoFim.set(motivo);
  }

  private cancelarTemporizador(): void {
    if (this.temporizador !== null) {
      clearTimeout(this.temporizador);
      this.temporizador = null;
    }
  }
}
