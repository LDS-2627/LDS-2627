import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ErroApi } from '../models/erro-api';
import { ApiClient } from './api-client';
import { UtilizadoresService } from './utilizadores';

describe('I063 — UtilizadoresService', () => {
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

  it('omite o filtro de estado em Todos e envia false para Inativos', async () => {
    await service.listar(1, 10, 'Ana');
    expect(api.get).toHaveBeenLastCalledWith('utilizadores', {
      numeroPagina: 1,
      tamanhoPagina: 10,
      pesquisa: 'Ana',
    });
    await service.listar(2, 10, 'Ana', false);
    expect(api.get).toHaveBeenLastCalledWith('utilizadores', {
      numeroPagina: 2,
      tamanhoPagina: 10,
      pesquisa: 'Ana',
      ativo: false,
    });
  });

  it('preserva IDs de 64 bits e separa dados, perfil e estado nos contratos HTTP', async () => {
    await service.obter(id);
    expect(api.get).toHaveBeenCalledWith(`utilizadores/${id}`);
    const dados = { nome: 'Ana', email: 'ana@example.test' };
    await service.editar(id, dados);
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}`, dados);
    await service.alterarPerfil(id, 'Operador');
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}/perfil`, { perfil: 'Operador' });
    await service.alterarEstado(id, false);
    expect(api.put).toHaveBeenLastCalledWith(`utilizadores/${id}/estado`, { ativo: false });
  });

  it('envia a palavra-passe apenas no pedido de criação', async () => {
    const dados = {
      nome: 'Ana',
      email: 'ana@example.test',
      perfil: 'Operador' as const,
      palavraPasse: 'teste-local',
    };
    await service.criar(dados);
    expect(api.post).toHaveBeenCalledWith('utilizadores', dados);
  });

  it('preserva a mensagem de email repetido da API', async () => {
    const erro = new ErroApi(409, 'CONFLITO', 'Já existe um utilizador com este email.');
    api.put.mockReturnValue(throwError(() => erro));
    await expect(service.editar(id, { nome: 'Ana', email: 'ana@example.test' })).rejects.toBe(erro);
  });
});
