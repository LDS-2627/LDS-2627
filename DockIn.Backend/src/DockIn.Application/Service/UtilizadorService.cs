using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Validacao;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;

namespace DockIn.Application.Service;

public class UtilizadorService : IUtilizadorService
{
    private readonly IUtilizadorRepository _repo;
    private readonly IPalavraPasseService _hasher;
    private readonly IAutorizacao _autorizacao;

    public UtilizadorService(IUtilizadorRepository repo, IPalavraPasseService hasher, IAutorizacao autorizacao)
    {
        _repo = repo;
        _hasher = hasher;
        _autorizacao = autorizacao;
    }

    public async Task<UtilizadorRespostaDTO> CriarUtilizador(CriarUtilizadorDTO dto)
    {
        _autorizacao.ExigirGestaoUtilizadores();
        ArgumentNullException.ThrowIfNull(dto);
        ValidarDados(dto.Nome, dto.Email);

        if (string.IsNullOrWhiteSpace(dto.PalavraPasse) || dto.PalavraPasse.Length > 100)
            throw new PedidoInvalidoException("Palavra-passe obrigatória, com até 100 caracteres.");

        if (string.IsNullOrWhiteSpace(dto.Perfil)) throw new PedidoInvalidoException("Perfil obrigatório.");

        var perfil = ConverterPerfil(dto.Perfil);
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _repo.ObterPorEmailAsync(email) != null)
            throw new ConflitoException("Já existe um utilizador com este email.");

        var user = Utilizador.Criar(dto.Nome, email, perfil);
        user.SetPasswordHash(_hasher.GerarHash(user, dto.PalavraPasse));

        await _repo.AdicionarAsync(user);
        await _repo.GuardarAsync();

        return UtilizadorMapper.ParaUtilizadorRespostaDTO(user);
    }

    public async Task<UtilizadorRespostaDTO> EditarUtilizador(long id, EditarUtilizadorDTO dto)
    {
        _autorizacao.ExigirGestaoUtilizadores();
        ArgumentNullException.ThrowIfNull(dto);
        ValidarDados(dto.Nome, dto.Email);
        var user = await ObterEntidade(id);
        var email = dto.Email.Trim().ToLowerInvariant();
        var existente = await _repo.ObterPorEmailAsync(email);
        if (existente != null && existente.Id != id)
            throw new ConflitoException("Já existe um utilizador com este email.");
        user.AlterarDados(dto.Nome, email);
        await _repo.GuardarAsync();
        return UtilizadorMapper.ParaUtilizadorRespostaDTO(user);
    }

    public async Task<UtilizadorRespostaDTO> AlterarPerfil(long id, string? perfilPedido)
    {
        _autorizacao.ExigirGestaoUtilizadores();

        // Só o nome do perfil: "1" ou "99" não podem passar por GestorStock nem por um perfil inexistente.
        if (string.IsNullOrWhiteSpace(perfilPedido))
        {
            throw new PedidoInvalidoException("Perfil inválido.");
        }

        var perfil = ConverterPerfil(perfilPedido);
        var user = await ObterEntidade(id);

        if (perfil != Perfil.Administrador)
        {
            await ExigirOutroAdministradorAtivo(user);
        }

        user.AtribuirPerfil(perfil);
        await _repo.GuardarAsync();
        return UtilizadorMapper.ParaUtilizadorRespostaDTO(user);
    }

    public async Task<UtilizadorRespostaDTO> AlterarEstado(long id, bool ativo)
    {
        _autorizacao.ExigirGestaoUtilizadores();
        var user = await ObterEntidade(id);
        if (ativo)
        {
            user.Ativar();
        }
        else
        {
            await ExigirOutroAdministradorAtivo(user);
            user.Desativar();
        }

        await _repo.GuardarAsync();
        return UtilizadorMapper.ParaUtilizadorRespostaDTO(user);
    }

    public Task<UtilizadorRespostaDTO> AtivarConta(long id)
    {
        return AlterarEstado(id, true);
    }

    public Task<UtilizadorRespostaDTO> DesativarConta(long id)
    {
        return AlterarEstado(id, false);
    }

    public async Task<UtilizadorRespostaDTO> ObterUtilizador(long id)
    {
        _autorizacao.ExigirGestaoUtilizadores();
        return UtilizadorMapper.ParaUtilizadorRespostaDTO(await ObterEntidade(id));
    }

    public async Task<PaginaUtilizadorDTO> ListarUtilizadores(FiltroUtilizadoresDTO filtro)
    {
        _autorizacao.ExigirGestaoUtilizadores();
        ArgumentNullException.ThrowIfNull(filtro);
        var pagina = filtro.NumeroPagina;
        var tamanho = filtro.TamanhoPagina;
        var ativo = filtro.Ativo;
        var pesquisa = filtro.Pesquisa;
        if (pagina < 1 || tamanho < 1 || tamanho > 100 || (long)(pagina - 1) * tamanho > int.MaxValue)
            throw new ArgumentException("Paginação inválida: página >= 1 e tamanho entre 1 e 100.");
        pesquisa = string.IsNullOrWhiteSpace(pesquisa) ? null : pesquisa.Trim();
        var total = await _repo.ContarAsync(pesquisa, ativo);
        var users = await _repo.ListarPaginadosAsync(pagina, tamanho, pesquisa, ativo);
        return new PaginaUtilizadorDTO
        {
            Itens = UtilizadorMapper.ParaListaUtilizadorRespostaDTO(users),
            NumeroPagina = pagina,
            TamanhoPagina = tamanho,
            Total = total.ToString(CultureInfo.InvariantCulture)
        };
    }

    private async Task<Utilizador> ObterEntidade(long id)
    {
        if (id <= 0) throw new ArgumentException("ID inválido.");
        return await _repo.ObterPorIdAsync(id) ?? throw new KeyNotFoundException("Utilizador não encontrado.");
    }

    // O sistema não pode ficar sem um Administrador ativo: ninguém voltaria a gerir contas (F001).
    // Só se verifica quando a conta afetada é, neste momento, um Administrador ativo.
    private async Task ExigirOutroAdministradorAtivo(Utilizador user)
    {
        if (user.Perfil != Perfil.Administrador || !user.Ativo)
        {
            return;
        }

        if (await _repo.ContarAdministradoresAtivosAsync() <= 1)
        {
            throw new ConflitoException(
                "Não é possível desativar nem retirar o perfil ao último Administrador ativo.",
                "ULTIMO_ADMINISTRADOR");
        }
    }

    // Só aceita o nome do perfil (sem distinguir maiúsculas), nunca o valor numérico.
    private static Perfil ConverterPerfil(string perfilPedido)
    {
        var nome = Enum.GetNames<Perfil>()
            .FirstOrDefault(n => string.Equals(n, perfilPedido.Trim(), StringComparison.OrdinalIgnoreCase));
        return nome is null
            ? throw new PedidoInvalidoException("Perfil inválido.")
            : Enum.Parse<Perfil>(nome);
    }

    private static void ValidarDados(string nome, string email)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Length > 100)
            throw new PedidoInvalidoException("Nome obrigatório, com até 100 caracteres.");
        if (string.IsNullOrWhiteSpace(email) || email.Length > 100 ||
            !ValidacaoEmail.TemFormatoValido(email.Trim()))
            throw new PedidoInvalidoException("Email inválido, com até 100 caracteres.");
    }
}