using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Utilizadores;

/// <summary>
/// Perfis aceites no contrato HTTP. Tem os mesmos nomes do enum Perfil do domínio,
/// para que o JSON aceite e recusado se mantenha igual.
/// </summary>
public enum PerfilUtilizador
{
    Administrador,
    GestorStock,
    Operador,
    Licitador
}

public sealed class CriarUtilizadorRequest
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, StringLength(100)] public string PalavraPasse { get; set; } = "";

    [Required] public PerfilUtilizador? Perfil { get; set; }
}

public sealed class EditarUtilizadorRequest
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";
}

public sealed class AlterarEstadoUtilizadorRequest
{
    [Required] public bool? Ativo { get; set; }
}

public sealed class AlterarPerfilUtilizadorRequest
{
    [Required] public string? Perfil { get; set; }
}
