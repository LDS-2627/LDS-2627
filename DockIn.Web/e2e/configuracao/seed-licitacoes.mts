// Prepara, através da API real, as licitações dos testes de sistema do Licitador.
// Reutiliza as que já existem e só cria as que faltam. Corre depois do seed principal,
// que garante as contas de teste.
import { LICITACOES, type ArtigoLicitacao } from '../dados/licitacoes.mts';
import { entrar, listar, pedido } from './seed.mts';

type Id = string | number;
interface Artigo {
  id: Id;
  nome: string;
  ativo: boolean;
}
interface Licitacao {
  id: Id;
  nomeArtigo: string;
  prazoSubmissao: string;
}
interface Proposta {
  id: Id;
}

export interface LicitacoesCenario {
  aberta: string;
  prazoTerminado: string;
  encerrada: string;
}

const UM_DIA = 24 * 60 * 60 * 1000;

function daquiA(milissegundos: number): string {
  return new Date(Date.now() + milissegundos).toISOString();
}

async function garantirArtigo(admin: string, dados: ArtigoLicitacao): Promise<Id> {
  const encontrados = await listar<Artigo>(
    `catalogo/artigos?pesquisa=${encodeURIComponent(dados.nome)}`,
    admin,
  );
  const artigo =
    encontrados.find((a) => a.nome === dados.nome) ??
    (await pedido<Artigo>('POST', 'catalogo/artigos', admin, { ...dados, descricao: null }));
  if (!artigo.ativo) throw new Error(`O artigo ${dados.nome} está inativo.`);
  return artigo.id;
}

function criarLicitacao(
  gestor: string,
  artigoId: Id,
  quantidadePretendida: string,
  prazoSubmissao: string,
): Promise<Licitacao> {
  return pedido<Licitacao>('POST', 'licitacoes', gestor, {
    artigoId,
    quantidadePretendida,
    prazoSubmissao,
  });
}

// O histórico do Gestor usa os parâmetros pagina e tamanho (diferentes das outras listas).
async function encerradas(gestor: string): Promise<Licitacao[]> {
  const itens: Licitacao[] = [];
  for (let pagina = 1; ; pagina++) {
    const resposta = await pedido<{ itens: Licitacao[]; total: string | number }>(
      'GET',
      `licitacoes/historico?pagina=${pagina}&tamanho=100`,
      gestor,
    );
    itens.push(...resposta.itens);
    if (itens.length >= Number(resposta.total) || resposta.itens.length === 0) return itens;
  }
}

// A API não aceita prazos no passado: cria-se com um prazo de segundos e espera-se que termine.
async function esperarPeloPrazo(prazoSubmissao: string): Promise<void> {
  const fim = Date.parse(prazoSubmissao) + 1_000;
  while (Date.now() < fim) {
    await new Promise((resolver) => setTimeout(resolver, 250));
  }
}

export async function semearLicitacoes(): Promise<LicitacoesCenario> {
  const admin = await entrar('administrador', 'Web');
  const gestor = await entrar('gestor', 'Web');
  const licitador = await entrar('licitador', 'Web');
  const outroLicitador = await entrar('outroLicitador', 'Web');

  const abertas = await listar<Licitacao>('licitacoes-abertas', licitador);
  const abertasDoArtigo = (nome: string) => abertas.filter((l) => l.nomeArtigo === nome);

  const { aberta, prazoTerminado, encerrada } = LICITACOES;

  // Aberta com pelo menos um dia de prazo, para não terminar a meio dos testes.
  const artigoAberta = await garantirArtigo(admin, aberta.artigo);
  const licitacaoAberta =
    abertasDoArtigo(aberta.artigo.nome).find(
      (l) => Date.parse(l.prazoSubmissao) > Date.now() + UM_DIA,
    ) ??
    (await criarLicitacao(gestor, artigoAberta, aberta.quantidadePretendida, daquiA(30 * UM_DIA)));

  const artigoTerminado = await garantirArtigo(admin, prazoTerminado.artigo);
  let licitacaoTerminada = abertasDoArtigo(prazoTerminado.artigo.nome).find(
    (l) => Date.parse(l.prazoSubmissao) < Date.now(),
  );
  if (!licitacaoTerminada) {
    licitacaoTerminada = await criarLicitacao(
      gestor,
      artigoTerminado,
      prazoTerminado.quantidadePretendida,
      daquiA(3_000),
    );
    await esperarPeloPrazo(licitacaoTerminada.prazoSubmissao);
  }

  const artigoEncerrada = await garantirArtigo(admin, encerrada.artigo);
  let licitacaoEncerrada = (await encerradas(gestor)).find(
    (l) => l.nomeArtigo === encerrada.artigo.nome,
  );
  if (!licitacaoEncerrada) {
    const nova = await criarLicitacao(
      gestor,
      artigoEncerrada,
      encerrada.quantidadePretendida,
      daquiA(UM_DIA),
    );
    const propostas = `licitacoes/${nova.id}/propostas`;
    await pedido('POST', propostas, licitador, encerrada.propostas.doLicitador);
    const selecionada = await pedido<Proposta>(
      'POST',
      propostas,
      outroLicitador,
      encerrada.propostas.selecionada,
    );
    await pedido('POST', propostas, outroLicitador, encerrada.propostas.naoSelecionada);
    licitacaoEncerrada = await pedido<Licitacao>(
      'POST',
      `licitacoes/${nova.id}/encerramento`,
      gestor,
      {
        justificacao: 'Encerramento do cenário dos testes E2E.',
        propostaSelecionadaId: selecionada.id,
      },
    );
  }

  return {
    aberta: String(licitacaoAberta.id),
    prazoTerminado: String(licitacaoTerminada.id),
    encerrada: String(licitacaoEncerrada.id),
  };
}
