using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Utilizadores;

public sealed class CriarUtilizadorRequest
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, StringLength(100)] public string PalavraPasse { get; set; } = "";

    [Required] public PerfilUtilizador? Perfil { get; set; }
}
