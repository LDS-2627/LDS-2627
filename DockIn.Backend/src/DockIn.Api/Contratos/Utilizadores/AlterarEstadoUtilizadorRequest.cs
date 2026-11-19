using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Utilizadores;

public sealed class AlterarEstadoUtilizadorRequest
{
    [Required] public bool? Ativo { get; set; }
}
