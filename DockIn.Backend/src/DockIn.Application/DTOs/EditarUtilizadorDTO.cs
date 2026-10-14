using System.ComponentModel.DataAnnotations;

namespace DockIn.Application.DTOs;

public class EditarUtilizadorDTO
{
    [Required(ErrorMessage = "Nome obrigatório.")]
    [StringLength(100, ErrorMessage = "O nome não pode exceder 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email obrigatório.")]
    [EmailAddress(ErrorMessage = "Email inválido.")]
    [StringLength(100, ErrorMessage = "O email não pode exceder 100 caracteres.")]
    public string Email { get; set; } = string.Empty;
}