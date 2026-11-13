import {
  HttpErrorResponse,
  HttpEvent,
  HttpHandlerFn,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { from, lastValueFrom } from 'rxjs';
import { AuthService } from '../services/auth';
import { ROTA_LOGIN } from './rota-inicial';

// Passa por todos os pedidos HTTP: acrescenta o token da sessão e, se a API
// responder 401 (token expirado ou revogado), termina a sessão local e volta ao login.
// O Angular exige que o interceptor devolva um Observable: o trabalho é feito
// com async/await em enviarComSessao e o from() só converte a Promise no fim.
export const sessaoInterceptor: HttpInterceptorFn = (pedido, seguinte) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return from(enviarComSessao(pedido, seguinte, auth, router));
};

async function enviarComSessao(
  pedido: HttpRequest<unknown>,
  seguinte: HttpHandlerFn,
  auth: AuthService,
  router: Router,
): Promise<HttpEvent<unknown>> {
  const token = auth.accessToken;

  // Sem sessão (ex.: o próprio pedido de login) o pedido segue sem alterações.
  if (!token) {
    return await lastValueFrom(seguinte(pedido));
  }

  const pedidoComToken = pedido.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

  try {
    return await lastValueFrom(seguinte(pedidoComToken));
  } catch (erro) {
    if (erro instanceof HttpErrorResponse && erro.status === 401) {
      auth.terminarSessaoLocal('revogada');
      await router.navigateByUrl(ROTA_LOGIN);
    }

    // O erro continua a chegar a quem fez o pedido, para mostrar a mensagem.
    throw erro;
  }
}
