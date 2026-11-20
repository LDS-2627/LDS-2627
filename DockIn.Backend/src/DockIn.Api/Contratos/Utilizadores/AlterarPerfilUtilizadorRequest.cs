using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Utilizadores;

public sealed class AlterarPerfilUtilizadorRequest
{
    [Required] public string? Perfil { get; set; }
}
