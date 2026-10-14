using Application.DTOs;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;
using Microsoft.AspNetCore.Identity;

namespace DockIn.Application.Servicos;

public class UtilizadorServico
{
    private readonly IUtilizadorRepository _utilizadorRepository;
    private readonly IPasswordHasher<Utilizador> _hasher;

    public UtilizadorServico(IUtilizadorRepository repo, IPasswordHasher<Utilizador> hasher)
    {
        _utilizadorRepository = repo;
        _hasher = hasher;
    }

   public async Task CriarUtilizador(CriarUtilizadorDTO dto)
{
    if (dto == null)
        throw new ArgumentException("Dados obrigatórios.");

    if (string.IsNullOrWhiteSpace(dto.Nome))
        throw new ArgumentException("Nome obrigatório.");

    if (string.IsNullOrWhiteSpace(dto.Email) ||
        !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
            .IsValid(dto.Email.Trim()))
    {
        throw new ArgumentException("Email inválido.");
    }

    if (string.IsNullOrWhiteSpace(dto.PalavraPasse))
        throw new ArgumentException("Palavra-passe obrigatória.");

    if (!dto.Perfil.HasValue ||
        !Enum.IsDefined(typeof(Domain.Enums.Perfil), dto.Perfil.Value))
    {
        throw new ArgumentException("Perfil inválido.");
    }

    var email = dto.Email.Trim().ToLowerInvariant();

    var existingUser = await _utilizadorRepository.ObterUserEmail(email);

    if (existingUser != null)
        throw new InvalidOperationException("Já existe um utilizador com este email.");

    var userModel = Utilizador.Criar(
        dto.Nome,
        email,
        dto.Perfil.Value
    );

    var hash = _hasher.HashPassword(userModel, dto.PalavraPasse);
    userModel.SetPasswordHash(hash);

    await _utilizadorRepository.CriarUser(userModel);
    await _utilizadorRepository.GuardarAlteracoes();
}

public async Task EditarUtilizador(long id, EditarUtilizadorDTO dto)
{
    if (id <= 0)
        throw new ArgumentException("ID inválido.");

    if (dto == null)
        throw new ArgumentException("Dados obrigatórios.");

    if (string.IsNullOrWhiteSpace(dto.Nome))
        throw new ArgumentException("Nome obrigatório.");

    if (string.IsNullOrWhiteSpace(dto.Email) ||
        !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
            .IsValid(dto.Email.Trim()))
    {
        throw new ArgumentException("Email inválido.");
    }

    var utilizador = await _utilizadorRepository.ObterUserId(id);

    if (utilizador == null)
        throw new KeyNotFoundException("Utilizador não encontrado.");

    var email = dto.Email.Trim().ToLowerInvariant();

    var existingUser = await _utilizadorRepository.ObterUserEmail(email);

    if (existingUser != null && existingUser.Id != utilizador.Id)
        throw new InvalidOperationException("Já existe um utilizador com este email.");

    utilizador.AlterarDados(dto.Nome.Trim(), email);

    await _utilizadorRepository.GuardarAlteracoes();
}

public async Task AlterarPerfil(long id, Domain.Enums.Perfil perfil)
{
    if (id <= 0)
        throw new ArgumentException("ID inválido.");

    if (!Enum.IsDefined(typeof(Domain.Enums.Perfil), perfil))
        throw new ArgumentException("Perfil inválido.");

    var utilizador = await _utilizadorRepository.ObterUserId(id);

    if (utilizador == null)
        throw new KeyNotFoundException("Utilizador não encontrado.");

    utilizador.AtribuirPerfil(perfil);

    await _utilizadorRepository.GuardarAlteracoes();
}

    public async Task DesativarConta(long id)
    {
        if (id <= 0)
            throw new ArgumentException("ID inválido."); // Middleware -> 400 Bad Request

        var utilizador = await _utilizadorRepository.ObterUserId(id);

        if (utilizador == null)
            throw new KeyNotFoundException("Utilizador não encontrado."); // Middleware -> 404 Not Found

        if (!utilizador.Ativo)
            throw new InvalidOperationException("A conta já está desativada."); // Middleware -> 400 ou 409 Conflict

        utilizador.Desativar();

        await _utilizadorRepository.GuardarAlteracoes();
    }
    
    public async Task AtivarConta(long id)
    {
        if (id <= 0)
            throw new ArgumentException("ID inválido."); // Middleware -> 400 Bad Request

        var utilizador = await _utilizadorRepository.ObterUserId(id);

        if (utilizador == null)
            throw new KeyNotFoundException("Utilizador não encontrado."); // Middleware -> 404 Not Found

        if (utilizador.Ativo)
            throw new InvalidOperationException("A conta já está ativa."); // Middleware -> 400 ou 409 Conflict

        utilizador.Ativar();

        await _utilizadorRepository.GuardarAlteracoes();
    }
    
    public async Task<UtilizadorRespostaDTO> ObterUtilizador(long id)
    {
        if (id <= 0)
            throw new ArgumentException("ID inválido.", nameof(id));

        var utilizador = await _utilizadorRepository.ObterUserId(id);

        if (utilizador == null)
            throw new KeyNotFoundException("Utilizador não encontrado.");

        return new UtilizadorRespostaDTO
        {
            Id = utilizador.Id,
            Nome = utilizador.Nome,
            Email = utilizador.EmailNormalizado,
            Perfil = utilizador.Perfil,
            Ativo = utilizador.Ativo
        };
    }

    public async Task<List<UtilizadorRespostaDTO>> ListarUtilizadores(
        int pagina = 1, int tamanho = 10)
    {
        if (pagina < 1)
            throw new ArgumentException(
                "A página deve ser pelo menos 1.", nameof(pagina));

        if (tamanho < 1 || tamanho > 100)
            throw new ArgumentException(
                "O tamanho deve estar entre 1 e 100.", nameof(tamanho));

        var utilizadores =
            await _utilizadorRepository.ObterUsersPaginados(pagina, tamanho);

        return utilizadores.Select(utilizador => new UtilizadorRespostaDTO
        {
            Id = utilizador.Id,
            Nome = utilizador.Nome,
            Email = utilizador.EmailNormalizado,
            Perfil = utilizador.Perfil,
            Ativo = utilizador.Ativo
        }).ToList();
    }
}