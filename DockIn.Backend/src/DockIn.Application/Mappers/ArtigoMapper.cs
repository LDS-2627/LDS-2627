using System.Globalization;
using DockIn.Application.Dtos.Artigos;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class ArtigoMapper
{
    public static Artigo ParaModelo(
        string nome,
        string? descricao,
        UnidadeMedida unidade,
        decimal nivelMinimoStock)
    {
        return Artigo.Criar(
            nome,
            descricao,
            unidade,
            nivelMinimoStock);
    }

    public static ArtigoDto ParaDto(this Artigo artigo)
    {
        return new ArtigoDto(
            artigo.Id.ToString(CultureInfo.InvariantCulture),
            artigo.Nome,
            artigo.Descricao,
            artigo.Unidade.ToString(),
            artigo.NivelMinimoStock.ToString(
                "0.###",
                CultureInfo.InvariantCulture),
            artigo.Ativo);
    }
}