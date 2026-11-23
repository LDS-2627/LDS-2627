// Relógio único dos ecrãs que dependem do instante atual; os testes substituem `agora`
// para controlar o tempo (plano de testes web, valores limite de datas e prazos).
export const RELOGIO = { agora: (): Date => new Date() };
