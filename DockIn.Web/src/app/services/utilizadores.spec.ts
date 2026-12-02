import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { UtilizadoresService } from './utilizadores';

describe('UtilizadoresService — F001', () => {
  let service: UtilizadoresService;
  let api: {
    get: ReturnType<typeof vi.fn>;
    post: ReturnType<typeof vi.fn>;
    put: ReturnType<typeof vi.fn>;
  };
  const id = '9223372036854775807';

  beforeEach(() => {
    api = {
      get: vi.fn().mockReturnValue(of({})),
      post: vi.fn().mockReturnValue(of({})),
      put: vi.fn().mockReturnValue(of({})),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ApiClient, useValue: api }] });
    service = TestBed.inject(UtilizadoresService);
  });

  it('TC-UT-WEB-UTI-020 — omite o filtro de estado ao consultar todas as contas', async () => {
    // Arrange — o cliente HTTP está preparado no beforeEach.
    // Act
    await service.listar(1, 10, 'Ana');
    // Assert
    expect(api.get).toHaveBeenLastCalledWith('utilizadores', {
      numeroPagina: 1,
      tamanhoPagina: 10,
      pesquisa: 'Ana',
    });
  });

  it('TC-UT-WEB-UTI-021 — envia false no filtro de contas inativas', async () => {
    // Arrange — o cliente HTTP está preparado no beforeEach.
    // Act
    await service.listar(2, 10, 'Ana', false);
    // Assert
    expect(api.get).toHaveBeenLastCalledWith('utilizadores', {
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: 'Ana',
      ativo: false,
    });
  });

  it('TC-UT-WEB-UTI-022 — preserva o ID de 64 bits na consulta da conta', async () => {
    // Arrange — id contém o valor de 64 bits como string.
    // Act
    await service.obter(id);
    // Assert
    expect(api.get).toHaveBeenCalledWith(`utilizadores/${id}`);
  });

  it('TC-UT-WEB-UTI-023 — envia apenas nome e email na edição e preserva o ID de 64 bits', async () => {
    // Arrange
    const dados = { nome: 'Ana', email: 'ana@example.test' };
    // Act
    await service.editar(id, dados);
    // Assert
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}`, dados);
  });

  it('TC-UT-WEB-UTI-024 — envia um único perfil no endpoint específico e preserva o ID', async () => {
    // Arrange — id contém o valor de 64 bits como string.
    // Act
    await service.alterarPerfil(id, 'Operador');
    // Assert
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}/perfil`, { perfil: 'Operador' });
  });

  it('TC-UT-WEB-UTI-025 — envia o estado no endpoint específico e preserva o ID', async () => {
    // Arrange — id contém o valor de 64 bits como string.
    // Act
    await service.alterarEstado(id, false);
    // Assert
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}/estado`, { ativo: false });
  });

  it('TC-UT-WEB-UTI-026 — envia a palavra-passe no pedido de criação', async () => {
    // Arrange
    const dados = {
      nome: 'Ana',
      email: 'ana@example.test',
      perfil: 'Operador' as const,
      palavraPasse: 'teste-local',
    };
    // Act
    await service.criar(dados);
    // Assert
    expect(api.post).toHaveBeenCalledWith('utilizadores', dados);
  });

  it('TC-UT-WEB-UTI-027 — preserva a mensagem de email repetido da API', async () => {
    // Arrange
    const erro = new ErroApi(409, 'CONFLITO', 'Já existe um utilizador com este email.');
    api.put.mockReturnValue(throwError(() => erro));
    // Act — capturar a rejeição permite verificá-la na fase Assert.
    const resultado = await service
      .editar(id, { nome: 'Ana', email: 'ana@example.test' })
      .catch((falha: unknown) => falha);
    // Assert
    expect(resultado).toBe(erro);
  });
});
