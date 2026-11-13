import { HttpErrorResponse } from '@angular/common/http';
import { Problema } from './tipos-api';

const MENSAGEM_GENERICA = 'Ocorreu um erro inesperado. Tente novamente mais tarde.';
const MENSAGEM_SEM_LIGACAO = 'Não foi possível contactar o servidor.';

// Erro único que os componentes recebem, seja qual for a origem da falha.
export class ErroApi extends Error {
  constructor(
    readonly status: number,
    readonly codigo: string,
    mensagem: string,
    readonly traceId?: string,
    readonly erros?: Record<string, string[]>,
  ) {
    super(mensagem);
    this.name = 'ErroApi';
  }
}

export function paraErroApi(erro: unknown): ErroApi {
  if (erro instanceof ErroApi) {
    return erro;
  }

  if (!(erro instanceof HttpErrorResponse)) {
    return new ErroApi(0, 'ERRO_DESCONHECIDO', MENSAGEM_GENERICA);
  }

  if (erro.status === 0) {
    return new ErroApi(0, 'SEM_LIGACAO', MENSAGEM_SEM_LIGACAO);
  }

  const problema = eProblema(erro.error) ? erro.error : null;

  // Nos 5xx não se mostra o detalhe ao utilizador; o traceId fica para diagnóstico.
  if (erro.status >= 500 || !problema) {
    return new ErroApi(
      erro.status,
      problema?.codigo ?? 'ERRO_DESCONHECIDO',
      MENSAGEM_GENERICA,
      problema?.traceId,
    );
  }

  return new ErroApi(
    erro.status,
    problema.codigo,
    problema.mensagem,
    problema.traceId,
    problema.erros,
  );
}

function eProblema(corpo: unknown): corpo is Problema {
  if (typeof corpo !== 'object' || corpo === null) {
    return false;
  }

  const valor = corpo as Record<string, unknown>;
  return typeof valor['codigo'] === 'string' && typeof valor['mensagem'] === 'string';
}
