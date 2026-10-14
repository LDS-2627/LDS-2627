using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contracts.Localizacoes;

public sealed record CriarLocalizacaoHttp(
    [Required] long? ArmazemId,
    [Required] string Codigo,
    [Required] string Tipo);

public sealed record AlterarLocalizacaoHttp(
    [Required] string Codigo,
    [Required] string Tipo);

public sealed record EstadoLocalizacaoHttp(
    [Required] bool? Ativa);
