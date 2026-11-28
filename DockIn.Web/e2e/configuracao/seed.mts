// Materializa e recupera o cenário fixo através da API real.
// Corre antes dos E2E ou manualmente com npm run e2e:seed.
import { pathToFileURL } from 'node:url';
import { CENARIO, EXISTENCIAS, PREFIXO_LOTE_VALIDADE } from '../dados/cenario.mts';
import { BASE_API, CONTAS, credenciais, type PerfilTeste } from './ambiente.mts';

type Id = string | number;

interface Pagina<T> {
  itens: T[];
  total: string | number;
}

interface Armazem {
  id: Id;
  nome: string;
  ativo: boolean;
}

interface Localizacao {
  localizacaoId: Id;
  codigo: string;
  ativo: boolean;
}

interface Artigo {
  id: Id;
  nome: string;
  unidade: string;
  requerValidade: boolean;
  nivelMinimoStock: string;
  ativo: boolean;
}

interface Existencia {
  artigoId: Id;
  loteId: Id;
  referenciaLote: string;
  quantidade: string | number;
  versao: Id;
  expirado: boolean;
}

export class ErroApi extends Error {
  readonly status: number;

  constructor(status: number, mensagem: string) {
    super(mensagem);
    this.status = status;
  }
}

export async function pedido<T>(
  metodo: string,
  caminho: string,
  token: string,
  corpo?: unknown,
): Promise<T> {
  const resposta = await fetch(`${BASE_API}/${caminho}`, {
    method: metodo,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: corpo === undefined ? undefined : JSON.stringify(corpo),
    signal: AbortSignal.timeout(30_000),
  });
  if (!resposta.ok) {
    throw new ErroApi(
      resposta.status,
      `${metodo} /${caminho} -> HTTP ${resposta.status}: ${await resposta.text()}`,
    );
  }
  return (await resposta.json()) as T;
}

export async function listar<T>(caminho: string, token: string): Promise<T[]> {
  const itens: T[] = [];
  for (let numeroPagina = 1; ; numeroPagina++) {
    const separador = caminho.includes('?') ? '&' : '?';
    const pagina = await pedido<Pagina<T>>(
      'GET',
      `${caminho}${separador}numeroPagina=${numeroPagina}&tamanhoPagina=30`,
      token,
    );
    itens.push(...pagina.itens);
    if (itens.length >= Number(pagina.total)) return itens;
    if (pagina.itens.length === 0) throw new Error(`Paginação inconsistente em ${caminho}.`);
  }
}

function unico<T>(itens: T[], corresponde: (item: T) => boolean, nome: string): T | undefined {
  const encontrados = itens.filter(corresponde);
  if (encontrados.length > 1) throw new Error(`Dados E2E duplicados: ${nome}.`);
  return encontrados[0];
}

export async function entrar(perfil: PerfilTeste, plataforma: 'Web' | 'Mobile'): Promise<string> {
  const sessao = await pedido<{ accessToken: string }>('POST', 'auth/sessoes', '', {
    ...credenciais(perfil),
    plataforma,
  });
  return sessao.accessToken;
}

async function garantirContas(admin: string): Promise<void> {
  for (const conta of CENARIO.contas) {
    try {
      await entrar(conta.perfil, conta.plataforma);
    } catch (erro) {
      // Falhas de rede ou do servidor não significam que a conta falta.
      if (!(erro instanceof ErroApi) || erro.status !== 401) throw erro;
      await pedido('POST', 'utilizadores', admin, {
        ...credenciais(conta.perfil),
        nome: conta.nome,
        perfil: conta.perfilNaApi,
      });
      await entrar(conta.perfil, conta.plataforma);
    }
  }
}

async function garantirDados(admin: string): Promise<void> {
  const armazens = await listar<Armazem>(
    `armazens?pesquisa=${encodeURIComponent(CENARIO.armazem.nome)}`,
    admin,
  );
  const armazem =
    unico(armazens, (a) => a.nome === CENARIO.armazem.nome, CENARIO.armazem.nome) ??
    (await pedido<Armazem>('POST', 'armazens', admin, CENARIO.armazem));
  if (!armazem.ativo) throw new Error('O armazém E2E está inativo.');

  const locais = await listar<Localizacao>(`localizacoes?armazemId=${armazem.id}`, admin);
  const localizacoes = {} as Record<keyof typeof CENARIO.localizacoes, Id>;
  for (const chave of Object.keys(CENARIO.localizacoes) as (keyof typeof localizacoes)[]) {
    const codigo = CENARIO.localizacoes[chave];
    const local =
      unico(locais, (l) => l.codigo === codigo, codigo) ??
      (await pedido<Localizacao>('POST', 'localizacoes', admin, {
        armazemId: armazem.id,
        codigo,
        tipo: 'Prateleira',
      }));
    if (!local.ativo) throw new Error(`A localização ${codigo} está inativa.`);
    localizacoes[chave] = local.localizacaoId;
  }

  const artigos = {} as Record<keyof typeof CENARIO.artigos, Id>;
  for (const chave of Object.keys(CENARIO.artigos) as (keyof typeof artigos)[]) {
    const dados = CENARIO.artigos[chave];
    const encontrados = await listar<Artigo>(
      `catalogo/artigos?pesquisa=${encodeURIComponent(dados.nome)}`,
      admin,
    );
    const artigo =
      unico(encontrados, (a) => a.nome === dados.nome, dados.nome) ??
      (await pedido<Artigo>('POST', 'catalogo/artigos', admin, dados));
    if (
      !artigo.ativo ||
      artigo.unidade !== dados.unidade ||
      artigo.requerValidade !== dados.requerValidade ||
      Number(artigo.nivelMinimoStock) !== Number(dados.nivelMinimoStock)
    ) {
      throw new Error(`O artigo ${dados.nome} foi alterado e não corresponde ao cenário E2E.`);
    }
    artigos[chave] = artigo.id;
  }

  const operador = await entrar('operador', 'Mobile');
  const gestor = await entrar('gestor', 'Web');
  for (const chave of Object.keys(localizacoes) as (keyof typeof localizacoes)[]) {
    const localizacaoId = localizacoes[chave];
    const consultar = () =>
      pedido<{ existencias: Existencia[] }>('GET', `localizacoes/${localizacaoId}/stock`, gestor);
    const esperadas = EXISTENCIAS.filter((e) => e.localizacao === chave);
    let { existencias } = await consultar();
    const pertenceAoCenario = (e: Existencia) =>
      (chave === 'comValidades' && e.referenciaLote.startsWith(PREFIXO_LOTE_VALIDADE)) ||
      esperadas.some((d) => d.referencia === e.referenciaLote);
    if (!existencias.every(pertenceAoCenario)) {
      throw new Error(
        `A localização ${CENARIO.localizacoes[chave]} contém lotes fora do cenário E2E.`,
      );
    }
    for (const dados of esperadas) {
      let existencia = unico(
        existencias,
        (e) => e.referenciaLote === dados.referencia,
        dados.referencia,
      );
      if (!existencia) {
        await pedido('POST', 'movimentos/entradas', operador, {
          localizacaoId,
          quantidade: dados.quantidadeEntrada,
          novoLote: {
            artigoId: artigos[dados.artigo],
            referencia: dados.referencia,
            ...(dados.validade ? { validade: dados.validade } : {}),
          },
        });
        ({ existencias } = await consultar());
        existencia = unico(
          existencias,
          (e) => e.referenciaLote === dados.referencia,
          dados.referencia,
        );
      }
      if (
        !existencia ||
        String(existencia.artigoId) !== String(artigos[dados.artigo]) ||
        existencia.expirado
      ) {
        throw new Error(
          `O lote ${dados.referencia} está ausente, expirado ou associado a outro artigo.`,
        );
      }
      if (Number(existencia.quantidade) !== Number(dados.quantidade)) {
        await pedido('POST', 'movimentos/ajustes', operador, {
          localizacaoId,
          loteId: existencia.loteId,
          quantidade: dados.quantidade,
          justificacao: 'Reposição do cenário fixo dos testes E2E.',
          versaoObservada: existencia.versao,
        });
      }
    }
  }

  await garantirDestinoAlocacao(admin, operador, gestor, armazem.id, locais);
}

// Destino das alocações (F006): os testes juntam-lhe o lote da origem, por isso o seed repõe a
// zero o que lá estiver. Só pode conter esse lote.
async function garantirDestinoAlocacao(
  admin: string,
  operador: string,
  gestor: string,
  armazemId: Id,
  locais: Localizacao[],
): Promise<void> {
  const codigo = CENARIO.destinoAlocacao;
  const loteDaOrigem = EXISTENCIAS.find((e) => e.localizacao === 'origemAlocacao')!.referencia;
  const destino =
    unico(locais, (l) => l.codigo === codigo, codigo) ??
    (await pedido<Localizacao>('POST', 'localizacoes', admin, {
      armazemId,
      codigo,
      tipo: 'Prateleira',
    }));
  if (!destino.ativo) throw new Error(`A localização ${codigo} está inativa.`);

  const { existencias } = await pedido<{ existencias: Existencia[] }>(
    'GET',
    `localizacoes/${destino.localizacaoId}/stock`,
    gestor,
  );
  if (existencias.some((e) => e.referenciaLote !== loteDaOrigem)) {
    throw new Error(`A localização ${codigo} contém lotes fora do cenário E2E.`);
  }
  for (const existencia of existencias.filter((e) => Number(e.quantidade) !== 0)) {
    await pedido('POST', 'movimentos/ajustes', operador, {
      localizacaoId: destino.localizacaoId,
      loteId: existencia.loteId,
      quantidade: '0',
      justificacao: 'Reposição do cenário fixo dos testes E2E.',
      versaoObservada: existencia.versao,
    });
  }
}

export async function semear(): Promise<void> {
  const admin = await entrar('administrador', 'Web');
  await garantirContas(admin);
  await garantirDados(admin);
  console.log(`Cenário E2E pronto (${CONTAS.gestor}, ${CONTAS.operador}, ${CONTAS.licitador}).`);
}

const executadoDiretamente =
  process.argv[1] !== undefined &&
  import.meta.url.toLowerCase() === pathToFileURL(process.argv[1]).href.toLowerCase();
if (executadoDiretamente) {
  semear().catch((erro: unknown) => {
    console.error(erro instanceof Error ? erro.message : erro);
    process.exitCode = 1;
  });
}
