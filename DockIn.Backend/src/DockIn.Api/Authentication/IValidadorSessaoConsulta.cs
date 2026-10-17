using System.Security.Claims;

namespace DockIn.Api.Authentication;

/// <summary>Adaptador de leitura da sessão validada pela I020; não implementa login.</summary>
public interface IValidadorSessaoConsulta
{
    Task<ClaimsPrincipal?> ValidarAsync(string token, CancellationToken cancellationToken);
}

internal sealed class SessaoConsultaNaoIntegrada : IValidadorSessaoConsulta
{
    // Sem o fornecedor de sessões da I020, nenhum token é aceite.
    public Task<ClaimsPrincipal?> ValidarAsync(string token, CancellationToken cancellationToken)
        => Task.FromResult<ClaimsPrincipal?>(null);
}
