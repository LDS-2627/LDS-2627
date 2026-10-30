using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Mappers;

public static class StockBaixoMapper
{
    public static PaginaDto<StockBaixoResposta> ToResposta(this PaginaDto<StockBaixoResultado> pagina)
    {
        var cultura = CultureInfo.InvariantCulture;
        return new PaginaDto<StockBaixoResposta>(pagina.Itens.Select(x => new StockBaixoResposta(
            x.ArtigoId.ToString(cultura), x.NomeArtigo, x.Unidade.ToString(),
            x.TotalDisponivel.ToString("0.###", cultura), x.NivelMinimoStock.ToString("0.###", cultura))).ToArray(),
            pagina.NumeroPagina, pagina.TamanhoPagina, pagina.Total);
    }
}
