using System.ComponentModel.DataAnnotations;
using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace DockIn.Infrastructure.Persistence;

// Arranque explícito, sem endpoint público e sem contornar permissões nos serviços de gestão.
public sealed class AdministradorInicial(IUtilizadorRepository repo, IPalavraPasseService hasher, IConfiguration config)
{
    public async Task CriarAsync()
    {
        var email = config["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["BootstrapAdmin:PalavraPasse"];
        var nome = config["BootstrapAdmin:Nome"] ?? "Administrador";
        if (string.IsNullOrWhiteSpace(email) || email.Length > 100 || !new EmailAddressAttribute().IsValid(email) ||
            string.IsNullOrWhiteSpace(password) || password.Length > 100 || string.IsNullOrWhiteSpace(nome) ||
            nome.Length > 100)
            throw new InvalidOperationException(
                "Configurar nome, email e palavra-passe válidos para o administrador inicial.");
        var existente = await repo.ObterUserEmail(email);
        if (existente != null)
        {
            if (!existente.Ativo || existente.Perfil != Perfil.Administrador)
                throw new InvalidOperationException(
                    "O email inicial já pertence a uma conta sem acesso de administrador.");
            return;
        }

        var user = Utilizador.Criar(nome, email, Perfil.Administrador);
        user.SetPasswordHash(hasher.GerarHash(user, password));
        await repo.CriarUser(user);
        await repo.GuardarAlteracoes();
    }
}