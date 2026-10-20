using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;

namespace DockIn.Application.Servicos;

public class AuthService : IAuthService
{
    private readonly IUtilizadorRepository _repo;
    private readonly IPalavraPasseService _palavrasPasse;
    private readonly ITokenService _tokens;
    private readonly ISessoesStore _sessoes;

    public AuthService(
        IUtilizadorRepository repo,
        IPalavraPasseService palavrasPasse,
        ITokenService tokens,
        ISessoesStore sessoes)
    {
        _repo = repo;
        _palavrasPasse = palavrasPasse;
        _tokens = tokens;
        _sessoes = sessoes;
    }

    public async Task<SessaoRespostaDTO> LoginAsync(LoginDTO dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.PalavraPasse))
        {
            throw new ArgumentException("Email e palavra-passe obrigatórios.");
        }

        if (dto.Plataforma is not ("Web" or "Mobile"))
        {
            throw new ArgumentException("Plataforma inválida.");
        }

        var user = await _repo.ObterUserEmail(dto.Email.Trim().ToLowerInvariant());
        if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciais inválidas.");
        }

        var resultado = _palavrasPasse.VerificarHash(user, user.PasswordHash, dto.PalavraPasse);
        if (resultado is not (ResultadoVerificacaoPalavraPasse.Valida
            or ResultadoVerificacaoPalavraPasse.RequerAtualizacao))
        {
            throw new UnauthorizedAccessException("Credenciais inválidas.");
        }

        if (!user.Ativo)
        {
            throw new AcessoNegadoException("Conta desativada.");
        }

        if (!PlataformaPermitida(user.Perfil, dto.Plataforma))
        {
            throw new AcessoNegadoException("Perfil sem acesso à plataforma indicada.");
        }

        if (resultado == ResultadoVerificacaoPalavraPasse.RequerAtualizacao)
        {
            user.SetPasswordHash(_palavrasPasse.GerarHash(user, dto.PalavraPasse));
            await _repo.GuardarAlteracoes();
        }

        var token = _tokens.Criar(user);
        _sessoes.Criar(token.Id, new SessaoAutenticada
        {
            UtilizadorId = user.Id,
            Perfil = user.Perfil.ToString(),
            Plataforma = dto.Plataforma
        }, token.ExpiraEm);
        return AutenticacaoMapper.ParaSessaoRespostaDTO(token, user);
    }

    public async Task<SessaoAutenticada?> ValidarAsync(string tokenId, long id)
    {
        var sessao = _sessoes.Obter(tokenId);
        if (sessao == null || sessao.UtilizadorId != id)
        {
            return null;
        }

        var user = await _repo.ObterUserId(id);
        if (user == null || user.Perfil.ToString() != sessao.Perfil ||
            !PlataformaPermitida(user.Perfil, sessao.Plataforma))
        {
            _sessoes.Remover(tokenId);
            return null;
        }

        if (!user.Ativo)
        {
            _sessoes.Remover(tokenId);
            throw new AcessoNegadoException("Conta desativada.");
        }

        return sessao;
    }

    public void Logout(string tokenId)
    {
        _sessoes.Remover(tokenId);
    }

    public async Task<UtilizadorAutenticadoDTO> ObterAtualAsync(long id)
    {
        var user = await _repo.ObterUserId(id)
                   ?? throw new UnauthorizedAccessException("Sessão inválida.");
        if (!user.Ativo)
        {
            throw new AcessoNegadoException("Conta desativada.");
        }

        return UtilizadorMapper.ParaUtilizadorAutenticadoDTO(user);
    }

    private static bool PlataformaPermitida(Perfil perfil, string plataforma)
    {
        switch (perfil)
        {
            case Perfil.Administrador:
            case Perfil.Licitador:
                return plataforma == "Web";
            case Perfil.GestorStock:
                return plataforma is "Web" or "Mobile";
            case Perfil.Operador:
                return plataforma == "Mobile";
            default:
                return false;
        }
    }
}