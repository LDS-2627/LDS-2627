// Dados de teste dos testes de sistema (plano de testes Web, secção 6), criados pela própria API.
// Não usa SQL: passa pelas regras do backend. Pode correr sempre: só cria o que ainda não existe.
//
// É executado automaticamente antes dos testes (e2e/configuracao/preparacao.mts) e também à mão:
//   npm run e2e:seed
//
// Credenciais: ver e2e/configuracao/ambiente.mts e .env.example na raiz do projeto.

import { pathToFileURL } from 'node:url';
import { BASE_API, CONTAS, credenciais, type PerfilTeste } from './ambiente.mts';

// ---------- Pedidos à API ----------

async function pedido<T>(metodo: string, caminho: string, token: string, corpo?: unknown): Promise<T> {
  const cabecalhos: Record<string, string> = { 'Content-Type': 'application/json' };
  if (token !== '') {
    cabecalhos['Authorization'] = `Bearer ${token}`;
  }

  let corpoJson: string | undefined;
  if (corpo !== undefined) {
    corpoJson = JSON.stringify(corpo);
  }

  const resposta = await fetch(`${BASE_API}/${caminho}`, {
    method: metodo,
    headers: cabecalhos,
    body: corpoJson,
  });

  if (!resposta.ok) {
    throw new Error(`${metodo} /${caminho} → HTTP ${resposta.status}: ${await resposta.text()}`);
  }

  return (await resposta.json()) as T;
}

// Inicia sessão e devolve o token. A plataforma faz parte da sessão: os movimentos exigem 'Mobile'.
async function entrar(perfil: PerfilTeste, plataforma: 'Web' | 'Mobile'): Promise<string> {
  const conta = credenciais(perfil);
  const semToken = '';
  const sessao = await pedido<{ accessToken: string }>('POST', 'auth/sessoes', semToken, {
    email: conta.email,
    palavraPasse: conta.palavraPasse,
    plataforma: plataforma,
  });
  return sessao.accessToken;
}

// ---------- Contas de teste ----------

async function contaExiste(perfil: PerfilTeste, plataforma: 'Web' | 'Mobile'): Promise<boolean> {
  try {
    await entrar(perfil, plataforma);
    return true;
  } catch {
    return false;
  }
}

// Cria a conta se ainda não for possível iniciar sessão com ela.
async function garantirConta(
  admin: string,
  perfil: PerfilTeste,
  plataforma: 'Web' | 'Mobile',
  nome: string,
  perfilNaApi: string,
): Promise<void> {
  if (await contaExiste(perfil, plataforma)) {
    return;
  }

  const conta = credenciais(perfil);
  await pedido('POST', 'utilizadores', admin, {
    nome: nome,
    email: conta.email,
    palavraPasse: conta.palavraPasse,
    perfil: perfilNaApi,
  });
  console.log(`  Conta criada: ${conta.email} (${perfilNaApi})`);
}

// ---------- Criação de cada tipo de dado ----------

async function criarArmazem(admin: string, nome: string): Promise<string> {
  const armazem = await pedido<{ id: string }>('POST', 'armazens', admin, {
    nome: nome,
    descricao: null,
  });
  return armazem.id;
}

async function criarLocalizacao(admin: string, armazemId: string, codigo: string): Promise<string> {
  const localizacao = await pedido<{ localizacaoId: string }>('POST', 'localizacoes', admin, {
    armazemId: armazemId,
    codigo: codigo,
    tipo: 'Prateleira',
  });
  return localizacao.localizacaoId;
}

async function criarArtigo(
  admin: string,
  nome: string,
  unidade: string,
  requerValidade: boolean,
  nivelMinimoStock: string,
): Promise<string> {
  const artigo = await pedido<{ id: string }>('POST', 'catalogo/artigos', admin, {
    nome: nome,
    descricao: null,
    unidade: unidade,
    requerValidade: requerValidade,
    nivelMinimoStock: nivelMinimoStock,
  });
  return artigo.id;
}

// Entrada de stock com um lote novo, sem validade.
async function registarEntrada(
  operador: string,
  localizacaoId: string,
  artigoId: string,
  referenciaLote: string,
  quantidade: string,
): Promise<void> {
  await pedido('POST', 'movimentos/entradas', operador, {
    localizacaoId: localizacaoId,
    quantidade: quantidade,
    novoLote: { artigoId: artigoId, referencia: referenciaLote },
  });
}

// Entrada de stock com um lote novo que tem data de validade (AAAA-MM-DD).
async function registarEntradaComValidade(
  operador: string,
  localizacaoId: string,
  artigoId: string,
  referenciaLote: string,
  quantidade: string,
  validade: string,
): Promise<void> {
  await pedido('POST', 'movimentos/entradas', operador, {
    localizacaoId: localizacaoId,
    quantidade: quantidade,
    novoLote: { artigoId: artigoId, referencia: referenciaLote, validade: validade },
  });
}

// Põe a zero a única existência da localização. O ajuste exige o lote e a versão atual,
// que só a consulta do Gestor devolve.
async function ajustarParaZero(operador: string, gestor: string, localizacaoId: string): Promise<void> {
  const consulta = await pedido<{ existencias: { loteId: string; versao: string }[] }>(
    'GET',
    `localizacoes/${localizacaoId}/stock`,
    gestor,
  );
  const existencia = consulta.existencias[0];

  await pedido('POST', 'movimentos/ajustes', operador, {
    localizacaoId: localizacaoId,
    loteId: existencia.loteId,
    quantidade: '0',
    justificacao: 'Dados de teste: existência com quantidade zero.',
    versaoObservada: existencia.versao,
  });
}

// Data AAAA-MM-DD a N dias de hoje (UTC), para a validade continuar válida em qualquer dia de execução.
function daquiA(dias: number): string {
  const milissegundosPorDia = 24 * 60 * 60 * 1000;
  const data = new Date(Date.now() + dias * milissegundosPorDia);
  return data.toISOString().slice(0, 10);
}

// Os dados de stock já foram criados se o artigo de teste existir no catálogo.
async function dadosExistem(admin: string): Promise<boolean> {
  const pesquisa = encodeURIComponent('Caixa arquivo E2E');
  const pagina = await pedido<{ total: string }>('GET', `catalogo/artigos?pesquisa=${pesquisa}`, admin);
  return pagina.total !== '0';
}

async function criarDados(admin: string): Promise<void> {
  // Um armazém com três localizações.
  const armazem = await criarArmazem(admin, 'Armazém E2E');
  const comStock = await criarLocalizacao(admin, armazem, 'E2E-A1');
  const aZero = await criarLocalizacao(admin, armazem, 'E2E-A2');
  await criarLocalizacao(admin, armazem, 'E2E-A3'); // fica sem registos de existência

  // Dois artigos: um contável sem validade e um contínuo com validade.
  const caixa = await criarArtigo(admin, 'Caixa arquivo E2E', 'Unidade', false, '20');
  const detergente = await criarArtigo(admin, 'Detergente E2E', 'Litro', true, '5.000');

  // Stock. As entradas são do Operador no Mobile.
  const operador = await entrar('operador', 'Mobile');

  // E2E-A1: 12 lotes de caixas (duas páginas de 10 na pesquisa) e 1 lote de detergente.
  for (let numero = 1; numero <= 12; numero++) {
    const referencia = `CX-E2E-${String(numero).padStart(2, '0')}`; // CX-E2E-01 … CX-E2E-12
    const quantidade = String(numero * 10);
    await registarEntrada(operador, comStock, caixa, referencia, quantidade);
  }
  await registarEntradaComValidade(operador, comStock, detergente, 'DET-E2E-01', '2.500', daquiA(60));

  // E2E-A2: um lote que entra com 5 e é ajustado para 0 (existência com quantidade zero).
  await registarEntrada(operador, aZero, caixa, 'CX-E2E-ZERO', '5');
  const gestor = await entrar('gestor', 'Web');
  await ajustarParaZero(operador, gestor, aZero);

  console.log(`  Dados criados: armazém ${armazem} com E2E-A1 (stock), E2E-A2 (a zero) e E2E-A3 (sem registos).`);
}

// ---------- Ponto de entrada ----------

export async function semear(): Promise<void> {
  const admin = await entrar('administrador', 'Web');

  // 1. Contas de teste, uma por perfil.
  await garantirConta(admin, 'gestor', 'Web', 'Gestor de Teste', 'GestorStock');
  await garantirConta(admin, 'operador', 'Mobile', 'Operador de Teste', 'Operador');
  await garantirConta(admin, 'licitador', 'Web', 'Licitador de Teste', 'Licitador');

  // 2. Armazém, localizações, artigos e stock.
  if (!(await dadosExistem(admin))) {
    await criarDados(admin);
  }

  console.log(`Dados de teste prontos (${CONTAS.gestor}, ${CONTAS.operador}, ${CONTAS.licitador}).`);
}

// Só corre sozinho quando o ficheiro é executado diretamente (npm run e2e:seed).
const executadoDiretamente =
  process.argv[1] !== undefined &&
  import.meta.url.toLowerCase() === pathToFileURL(process.argv[1]).href.toLowerCase();

if (executadoDiretamente) {
  semear().catch((erro: unknown) => {
    if (erro instanceof Error) {
      console.error(erro.message);
    } else {
      console.error(erro);
    }
    process.exit(1);
  });
}
