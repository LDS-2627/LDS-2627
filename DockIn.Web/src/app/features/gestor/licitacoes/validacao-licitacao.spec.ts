import { Artigo } from '../../../models/inventario';
import { idLicitacaoValido, validarCriacao } from './validacao-licitacao';

const ARTIGO: Artigo = {
  id: '1',
  nome: 'Artigo',
  descricao: null,
  unidade: 'Litro',
  ativo: true,
  requerValidade: false,
  nivelMinimoStock: '0',
};
const AGORA = Date.parse('2030-01-01T00:00:00Z');
const PRAZO = '2030-01-02T12:00:00Z';

describe('TC-UT-WEB-LIC-002 — Validação da criação (F015)', () => {
  it.each([null, { ...ARTIGO, ativo: false }])('recusa artigo ausente ou inativo', (artigo) => {
    // Arrange — quantidade e prazo válidos
    // Act
    const resultado = validarCriacao(artigo, '1', PRAZO, AGORA);
    // Assert
    expect(resultado.erro).toBe('Selecione um artigo ativo.');
  });
  it.each(['', '-1', '0', '0.000', '1.0001', '1000000000000000'])(
    'recusa quantidade inválida %s',
    (quantidade) => {
      // Arrange — artigo Litro e prazo válido
      // Act
      const resultado = validarCriacao(ARTIGO, quantidade, PRAZO, AGORA);
      // Assert
      expect(resultado.pedido).toBeUndefined();
    },
  );
  it.each(['Unidade', 'Caixa'])('recusa casas decimais para %s', (unidade) => {
    // Arrange
    const artigo = { ...ARTIGO, unidade };
    // Act
    const resultado = validarCriacao(artigo, '1.1', PRAZO, AGORA);
    // Assert
    expect(resultado.erro).toContain('não aceita casas decimais');
  });
  it.each(['', 'inválido', '2029-12-31T23:59:59Z', '2030-01-01T00:00:00Z'])(
    'recusa prazo ausente, inválido ou não futuro: %s',
    (prazo) => {
      // Arrange — relógio fixado em AGORA
      // Act
      const resultado = validarCriacao(ARTIGO, '1', prazo, AGORA);
      // Assert
      expect(resultado.erro).toContain('futuras');
    },
  );
  it.each(['Litro', 'Quilograma'])('preserva três casas e normaliza a vírgula em %s', (unidade) => {
    // Arrange
    const artigo = { ...ARTIGO, unidade, id: '9007199254740993' };
    // Act
    const resultado = validarCriacao(artigo, '999999999999999,001', PRAZO, AGORA);
    // Assert
    expect(resultado.pedido).toEqual({
      artigoId: artigo.id,
      quantidadePretendida: '999999999999999.001',
      prazoSubmissao: '2030-01-02T12:00:00.000Z',
    });
  });
  it.each(['0', '-1', 'abc', '1/2', '9223372036854775808'])('recusa ID inválido %s', (id) => {
    // Arrange — ID recebido da caixa de consulta
    // Act
    const valido = idLicitacaoValido(id);
    // Assert
    expect(valido).toBe(false);
  });
  it('aceita o limite de Int64 sem conversão para number', () => {
    // Arrange
    const id = '9223372036854775807';
    // Act
    const valido = idLicitacaoValido(id);
    // Assert
    expect(valido).toBe(true);
  });
});
