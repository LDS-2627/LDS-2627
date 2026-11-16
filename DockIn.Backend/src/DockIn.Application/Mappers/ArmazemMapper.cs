using System.Globalization;
using DockIn.Application.DTOs.Armazem;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class ArmazemMapper
{
    public static Armazem ParaModelo(CriarArmazemDTO dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return Armazem.Criar(dto.Nome, dto.Descricao);
    }

    public static ArmazemDTO ParaDTO(this Armazem armazem)
    {
        ArgumentNullException.ThrowIfNull(armazem);

        return new ArmazemDTO(
            armazem.Id.ToString(CultureInfo.InvariantCulture),
            armazem.Nome,
            armazem.Descricao,
            armazem.Ativo);
    }
}