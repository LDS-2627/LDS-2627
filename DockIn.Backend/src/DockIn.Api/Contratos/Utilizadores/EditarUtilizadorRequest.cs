using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Utilizadores;

public sealed class EditarUtilizadorRequest
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";
}
