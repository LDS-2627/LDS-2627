import { HttpErrorResponse } from '@angular/common/http';
import { ErroApi, paraErroApi } from './erro-api';

describe('paraErroApi', () => {
  it('usa o código e a mensagem do Problema devolvido pela API', () => {
    const resposta = new HttpErrorResponse({
      status: 409,
      error: {
        codigo: 'STOCK_INSUFICIENTE',
        mensagem: 'A quantidade pedida excede o stock disponível.',
        traceId: 'abc',
        erros: { quantidade: ['Excede o disponível.'] },
      },
    });

    const erro = paraErroApi(resposta);

    expect(erro).toBeInstanceOf(ErroApi);
    expect(erro.status).toBe(409);
    expect(erro.codigo).toBe('STOCK_INSUFICIENTE');
    expect(erro.message).toBe('A quantidade pedida excede o stock disponível.');
    expect(erro.traceId).toBe('abc');
    expect(erro.erros).toEqual({ quantidade: ['Excede o disponível.'] });
  });

  it('mostra uma mensagem genérica num erro 5xx, sem expor o detalhe', () => {
    const resposta = new HttpErrorResponse({
      status: 500,
      error: { codigo: 'ERRO_INTERNO', mensagem: 'NullReferenceException em ...', traceId: 't1' },
    });

    const erro = paraErroApi(resposta);

    expect(erro.codigo).toBe('ERRO_INTERNO');
    expect(erro.message).not.toContain('NullReferenceException');
    expect(erro.traceId).toBe('t1');
  });

  it('identifica a falta de ligação ao servidor (status 0)', () => {
    const erro = paraErroApi(new HttpErrorResponse({ status: 0 }));

    expect(erro.codigo).toBe('SEM_LIGACAO');
    expect(erro.message).toBe('Não foi possível contactar o servidor.');
  });

  it('usa uma mensagem genérica quando o corpo não segue o formato Problema', () => {
    const erro = paraErroApi(
      new HttpErrorResponse({ status: 404, error: '<html>Not Found</html>' }),
    );

    expect(erro.status).toBe(404);
    expect(erro.codigo).toBe('ERRO_DESCONHECIDO');
  });

  it('converte erros que não são HTTP num ErroApi genérico', () => {
    const erro = paraErroApi(new TypeError('falha'));

    expect(erro.codigo).toBe('ERRO_DESCONHECIDO');
  });
});
