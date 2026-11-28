import { Id, Quantidade } from './tipos-api';

// Corpo de POST /inventario/alocacoes (F006). Os nomes têm de ser exatamente estes:
// a API não conhece "origem" nem "destino". Não leva versão: o conflito é detetado na gravação.
export interface PedidoAlocacao {
  loteId: Id;
  localizacaoOrigemId: Id;
  localizacaoDestinoId: Id;
  quantidade: Quantidade;
}

// Resposta 200 de POST /inventario/alocacoes: as quantidades já atualizadas pelo servidor.
export interface AlocacaoStock {
  loteId: Id;
  origem: ExistenciaAlocada;
  destino: ExistenciaAlocada;
}

export interface ExistenciaAlocada {
  localizacaoId: Id;
  quantidade: Quantidade;
  versao: string;
}
