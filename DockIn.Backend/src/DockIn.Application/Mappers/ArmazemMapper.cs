using System.Globalization;
using DockIn.Application.Dtos.Armazem;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class ArmazemMapper
{
    public static Armazem ParaModelo(CriarArmazemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return Armazem.Criar(dto.Nome, dto.Descricao);
    }

    public static ArmazemDto ParaDto(this Armazem armazem)
    {
        ArgumentNullException.ThrowIfNull(armazem);

        return new ArmazemDto(
            armazem.Id.ToString(CultureInfo.InvariantCulture),
            armazem.Nome,
            armazem.Descricao,
            armazem.Ativo);
    }
}