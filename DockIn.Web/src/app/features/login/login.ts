import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ROTA_INICIAL } from '../../core/rota-inicial';
import { ErroApi, paraErroApi } from '../../models/erro-api';
import { AuthService, MotivoFimSessao } from '../../services/auth';
import { MensagemErro } from '../../shared/mensagem-erro/mensagem-erro';

// Texto mostrado no login conforme a razão por que a sessão anterior terminou.
const AVISO_FIM_SESSAO: Record<MotivoFimSessao, string> = {
  logout: 'Sessão terminada.',
  expirada: 'A sessão expirou. Inicie sessão novamente.',
  revogada: 'A sessão deixou de ser válida. Inicie sessão novamente.',
};

@Component({
  imports: [FormsModule, MensagemErro],
  selector: 'app-login',
  styleUrl: './login.scss',
  templateUrl: './login.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected email = '';
  protected palavraPasse = '';

  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly aEnviar = signal(false);
  protected readonly aviso = computed(() => {
    const motivo = this.auth.motivoFimSessao();
    return motivo ? AVISO_FIM_SESSAO[motivo] : null;
  });

  protected async entrar(): Promise<void> {
    if (this.aEnviar()) {
      return;
    }

    this.erro.set(null);
    this.aEnviar.set(true);

    try {
      const utilizador = await this.auth.iniciarSessao(this.email.trim(), this.palavraPasse);
      await this.router.navigateByUrl(ROTA_INICIAL[utilizador.perfil]);
    } catch (erro) {
      // Mostra a mensagem que a API devolveu (ex.: "Credenciais inválidas.").
      this.erro.set(paraErroApi(erro));
      this.palavraPasse = '';
    } finally {
      this.aEnviar.set(false);
    }
  }
}
