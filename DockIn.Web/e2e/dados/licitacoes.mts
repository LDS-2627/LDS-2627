// Cenário das licitações dos testes de sistema do Licitador (plano de testes Web, secção 6),
// sem credenciais nem IDs da base de dados. Cada licitação reconhece-se pelo artigo, que só
// existe para estes testes.
export interface ArtigoLicitacao {
  nome: string;
  unidade: 'Unidade';
  requerValidade: false;
  nivelMinimoStock: string;
}

export interface PropostaCenario {
  valorTotal: string;
  prazoEntregaDias: number;
}

function artigo(nome: string): ArtigoLicitacao {
  return { nome, unidade: 'Unidade', requerValidade: false, nivelMinimoStock: '0' };
}

export const LICITACOES = {
  // Aberta, com o prazo de submissão no futuro: recebe as propostas dos testes.
  aberta: { artigo: artigo('Paletes E2E'), quantidadePretendida: '40' },
  // Aberta, mas com o prazo já terminado (terminar o prazo não encerra a licitação).
  prazoTerminado: { artigo: artigo('Etiquetas E2E'), quantidadePretendida: '500' },
  // Encerrada pelo Gestor, com propostas dos dois licitadores e uma delas selecionada.
  encerrada: {
    artigo: artigo('Fita adesiva E2E'),
    quantidadePretendida: '12',
    propostas: {
      doLicitador: { valorTotal: '150.00', prazoEntregaDias: 10 },
      selecionada: { valorTotal: '175.50', prazoEntregaDias: 8 },
      naoSelecionada: { valorTotal: '190.00', prazoEntregaDias: 5 },
    },
  },
} as const;
