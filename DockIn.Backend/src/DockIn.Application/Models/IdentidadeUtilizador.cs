using DockIn.Domain.Enums;

namespace DockIn.Application.Models;

public enum Plataforma
{
    Web,
    Mobile
}

public enum OperacaoAutorizada
{
    SubmeterProposta
}

public sealed record IdentidadeUtilizador(long UtilizadorId, Perfil Perfil, Plataforma Plataforma);