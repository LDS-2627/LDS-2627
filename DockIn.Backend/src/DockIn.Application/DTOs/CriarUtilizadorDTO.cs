using System.ComponentModel.DataAnnotations;
using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public class CriarUtilizadorDTO
{
    [Required] [StringLength(100)] public string Nome { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required] [StringLength(100)] public string PalavraPasse { get; set; } = string.Empty;

    [Required] public Perfil? Perfil { get; set; }
}