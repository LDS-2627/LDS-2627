// Testa a recuperação local do seed; os E2E continuam a usar a API real.
// Executar: node --test e2e/configuracao/seed.test.mts
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { CENARIO, EXISTENCIAS } from '../dados/cenario.mts';
import { semear } from './seed.mts';

interface Registo {
  [chave: string]: unknown;
}

test('recupera uma preparação interrompida, repõe quantidades e não duplica dados', async (t) => {
  // Credenciais fictícias apenas neste processo. Nenhum pedido sai para a API.
  const anteriores = { ...process.env };
  process.env.E2E_ADMIN_EMAIL = 'admin@teste.invalid';
  process.env.E2E_ADMIN_PALAVRA_PASSE = 'teste';
  process.env.E2E_PALAVRA_PASSE = 'teste';
  t.after(() => {
    process.env = anteriores;
  });

  const armazens: Registo[] = [];
  const locais: Registo[] = [];
  const artigos: Registo[] = [];
  const stock: Registo[] = [];
  const contas = new Set<string>(['admin@teste.invalid']);
  let id = 0;
  let entradas = 0;
  let escritas = 0;
  let interromper = true;
  let falharSessao = false;

  t.mock.method(globalThis, 'fetch', async (endereco: string, opcoes: RequestInit) => {
    const url = new URL(endereco);
    const rota = url.pathname;
    const corpo = opcoes.body ? (JSON.parse(String(opcoes.body)) as Registo) : {};
    const resposta = (dados: unknown, status = 200) => Response.json(dados, { status });
    if (rota === '/auth/sessoes') {
      if (falharSessao && corpo.email !== 'admin@teste.invalid') return resposta({}, 503);
      return contas.has(String(corpo.email))
        ? resposta({ accessToken: 'token-ficticio' })
        : resposta({}, 401);
    }
    if (rota === '/utilizadores') {
      escritas++;
      contas.add(String(corpo.email));
      return resposta(corpo, 201);
    }
    const colecao =
      rota === '/armazens'
        ? armazens
        : rota === '/localizacoes'
          ? locais
          : rota === '/catalogo/artigos'
            ? artigos
            : undefined;
    if (colecao) {
      if (opcoes.method === 'GET')
        return resposta({ itens: colecao, total: String(colecao.length) });
      escritas++;
      const registo = { ...corpo, id: String(++id), localizacaoId: String(id), ativo: true };
      colecao.push(registo);
      return resposta(registo, 201);
    }
    const consulta = /^\/localizacoes\/(\d+)\/stock$/.exec(rota);
    if (consulta)
      return resposta({ existencias: stock.filter((e) => e.localizacaoId === consulta[1]) });
    if (rota === '/movimentos/entradas') {
      // Simula uma resposta perdida depois de a terceira entrada ficar persistida.
      escritas++;
      entradas++;
      const lote = corpo.novoLote as Registo;
      assert.ok(
        !stock.some((e) => e.referenciaLote === lote.referencia),
        'não pode duplicar lotes',
      );
      stock.push({
        localizacaoId: corpo.localizacaoId,
        artigoId: lote.artigoId,
        loteId: String(++id),
        referenciaLote: lote.referencia,
        quantidade: corpo.quantidade,
        versao: '1',
        expirado: false,
      });
      if (interromper && entradas === 3) throw new TypeError('Ligação interrompida após persistir');
      return resposta({}, 201);
    }
    if (rota === '/movimentos/ajustes') {
      escritas++;
      const existencia = stock.find((e) => e.loteId === corpo.loteId)!;
      assert.equal(corpo.versaoObservada, existencia.versao);
      existencia.quantidade = corpo.quantidade;
      existencia.versao = String(Number(existencia.versao) + 1);
      return resposta({});
    }
    assert.fail(`Pedido inesperado: ${opcoes.method} ${rota}`);
  });

  await assert.rejects(semear(), /Ligação interrompida/);
  assert.equal(stock.length, 3);
  interromper = false;
  await semear();
  assert.equal(armazens.length, 1);
  // As localizações do cenário mais o destino das alocações.
  assert.equal(locais.length, Object.keys(CENARIO.localizacoes).length + 1);
  assert.equal(artigos.length, Object.keys(CENARIO.artigos).length);
  assert.equal(stock.length, EXISTENCIAS.length);
  for (const esperada of EXISTENCIAS) {
    assert.equal(
      Number(stock.find((e) => e.referenciaLote === esperada.referencia)!.quantidade),
      Number(esperada.quantidade),
    );
  }

  const escritasAntes = escritas;
  await semear();
  assert.equal(escritas, escritasAntes, 'cenário pronto não deve voltar a escrever dados');

  stock[0].quantidade = '999';
  await semear();
  assert.equal(Number(stock[0].quantidade), Number(EXISTENCIAS[0].quantidade));
  assert.equal(stock.length, EXISTENCIAS.length);

  falharSessao = true;
  const antesDaFalha = escritas;
  await assert.rejects(semear(), /HTTP 503/);
  assert.equal(escritas, antesDaFalha, 'erro de serviço não deve tentar criar contas');
  falharSessao = false;

  const vazio = locais.find((l) => l.codigo === CENARIO.localizacoes.semRegistos)!;
  stock.push({ localizacaoId: vazio.localizacaoId, referenciaLote: 'EXTRA' });
  await assert.rejects(semear(), /lotes fora do cenário/);
});
