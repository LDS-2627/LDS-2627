// Lotes dos alertas de validade (F009). A referência inclui a data de validade: em cada dia de
// execução criam-se os lotes desse dia e os anteriores permanecem, sem serem alterados.
export const PREFIXO_LOTE_VALIDADE = 'VAL-E2E-';
// Lote dentro da janela, mas com quantidade 0: não pode gerar alerta (F009).
export const PREFIXO_LOTE_VALIDADE_ZERO = `${PREFIXO_LOTE_VALIDADE}ZERO-`;

const MILISSEGUNDOS_POR_DIA = 86_400_000;

function dataUtcDaquiA(dias: number): string {
  return new Date(Date.now() + dias * MILISSEGUNDOS_POR_DIA).toISOString().slice(0, 10);
}

export const VALIDADES = {
  hoje: dataUtcDaquiA(0),
  ultimoDiaDaJanela: dataUtcDaquiA(30),
  foraDaJanela: dataUtcDaquiA(31),
} as const;

// Cenário real dos E2E, sem credenciais nem IDs da base de dados.
export const CENARIO = {
  armazem: { nome: 'Armazém E2E', descricao: null },
  localizacoes: {
    comStock: 'E2E-A1',
    aZero: 'E2E-A2',
    semRegistos: 'E2E-A3',
    comValidades: 'E2E-A4',
    origemAlocacao: 'E2E-B1',
  },
  // Destino das alocações (F006). Fica fora de "localizacoes" porque os testes lhe juntam o lote
  // da origem; o seed repõe-no a zero em cada execução.
  destinoAlocacao: 'E2E-B2',
  artigos: {
    caixa: {
      nome: 'Caixa arquivo E2E',
      descricao: null,
      unidade: 'Unidade',
      requerValidade: false,
      nivelMinimoStock: '20',
    },
    detergente: {
      nome: 'Detergente E2E',
      descricao: null,
      unidade: 'Litro',
      requerValidade: true,
      nivelMinimoStock: '5.000',
    },
    // Só tem os lotes dos alertas de validade.
    iogurte: {
      nome: 'Iogurte E2E',
      descricao: null,
      unidade: 'Unidade',
      requerValidade: true,
      nivelMinimoStock: '0',
    },
    // Sem stock e com mínimo zero: nunca gera alerta de stock baixo (F010).
    semMinimo: {
      nome: 'Artigo sem mínimo E2E',
      descricao: null,
      unidade: 'Unidade',
      requerValidade: false,
      nivelMinimoStock: '0',
    },
    // Artigo só das alocações, para não alterar as contagens das consultas de existências.
    palete: {
      nome: 'Palete alocação E2E',
      descricao: null,
      unidade: 'Unidade',
      requerValidade: false,
      nivelMinimoStock: '0',
    },
  },
  contas: [
    { perfil: 'gestor', plataforma: 'Web', nome: 'Gestor de Teste', perfilNaApi: 'GestorStock' },
    {
      perfil: 'operador',
      plataforma: 'Mobile',
      nome: 'Operador de Teste',
      perfilNaApi: 'Operador',
    },
    {
      perfil: 'licitador',
      plataforma: 'Web',
      nome: 'Licitador de Teste',
      perfilNaApi: 'Licitador',
    },
    {
      perfil: 'outroLicitador',
      plataforma: 'Web',
      nome: 'Outro Licitador de Teste',
      perfilNaApi: 'Licitador',
    },
  ],
  pesquisaSemResultados: 'nao-existe-e2e',
} as const;

export interface ExistenciaCenario {
  artigo: keyof typeof CENARIO.artigos;
  localizacao: keyof typeof CENARIO.localizacoes;
  referencia: string;
  quantidade: string;
  quantidadeEntrada: string;
  // Validade dos lotes novos; os já existentes conservam a sua data.
  validade?: string;
}

export const EXISTENCIAS: readonly ExistenciaCenario[] = [
  ...Array.from({ length: 12 }, (_, i): ExistenciaCenario => ({
    artigo: 'caixa',
    localizacao: 'comStock',
    referencia: `CX-E2E-${String(i + 1).padStart(2, '0')}`,
    quantidade: String((i + 1) * 10),
    quantidadeEntrada: String((i + 1) * 10),
  })),
  {
    artigo: 'detergente',
    localizacao: 'comStock',
    referencia: 'DET-E2E-01',
    quantidade: '2.500',
    quantidadeEntrada: '2.500',
    validade: '2099-12-31',
  },
  {
    artigo: 'caixa',
    localizacao: 'aZero',
    referencia: 'CX-E2E-ZERO',
    quantidade: '0',
    quantidadeEntrada: '5',
  },
  ...Object.values(VALIDADES).map((validade): ExistenciaCenario => ({
    artigo: 'iogurte',
    localizacao: 'comValidades',
    referencia: `${PREFIXO_LOTE_VALIDADE}${validade}`,
    quantidade: '5',
    quantidadeEntrada: '5',
    validade,
  })),
  {
    artigo: 'iogurte',
    localizacao: 'comValidades',
    referencia: `${PREFIXO_LOTE_VALIDADE_ZERO}${VALIDADES.hoje}`,
    quantidade: '0',
    quantidadeEntrada: '5',
    validade: VALIDADES.hoje,
  },
  // Origem das alocações: o seed repõe as 50 unidades antes de cada execução.
  {
    artigo: 'palete',
    localizacao: 'origemAlocacao',
    referencia: 'PAL-E2E-01',
    quantidade: '50',
    quantidadeEntrada: '50',
  },
];
