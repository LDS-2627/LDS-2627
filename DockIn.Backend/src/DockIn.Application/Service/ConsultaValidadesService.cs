
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Domain.Models;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Service;

public sealed class ConsultaValidadesService(
    IConsultaValidadesRepository repository,
    IAutorizacao autorizacao,
    TimeProvider relogio)
{
    // Método principal: recebe os filtros da API e devolve
    // uma página de alertas de validade no formato DTO.
    public async Task<PaginaValidadesDto> ConsultarAsync(
        FiltroValidadesDto filtro,
        CancellationToken cancellationToken = default)
    {
        // 1. Verifica se a operação está autorizada.
        autorizacao.ExigirConsultaExistencias();

        // 2. Impede que o filtro seja nulo.
        ArgumentNullException.ThrowIfNull(filtro);

        // 3. Valida a paginação e os identificadores recebidos.
        ValidarPaginacao(filtro);
        ValidarIdentificadores(filtro);

        // 4. Obtém a data UTC atual do servidor.
        // Não utiliza uma data enviada pelo utilizador.
        var dataReferencia = DateOnly.FromDateTime(
            relogio.GetUtcNow().UtcDateTime);

        // 5. Cria a política de validade.
        // A política define as regras da consulta:
        // - antecedência de 30 dias;
        // - incluir lotes expirados;
        // - excluir stock com quantidade zero.
        var politica = new PoliticaValidade
        {
            DataReferencia = dataReferencia,
            AntecedenciaDias = 30,
            IncluirExpirados = true,
            IncluirQuantidadeZero = false
        };

        // 6. Remove espaços no início e no fim da pesquisa.
        var filtroNormalizado = filtro with
        {
            Pesquisa = filtro.Pesquisa?.Trim()
        };

        // 7. Converte o DTO da API para o modelo interno
        // FiltroInventario, previsto no M3 v02.
        var filtroInventario = new FiltroInventario
        {
            ArmazemId = filtroNormalizado.ArmazemId,
            LocalizacaoId = filtroNormalizado.LocalizacaoId,
            ArtigoId = filtroNormalizado.ArtigoId,
            LoteId = filtroNormalizado.LoteId,
            Pesquisa = filtroNormalizado.Pesquisa,
            NumeroPagina = filtroNormalizado.NumeroPagina,
            TamanhoPagina = filtroNormalizado.TamanhoPagina
        };

        // 8. Executa a consulta no repositório.
        // O repositório recebe modelos internos,
        // e não DTOs da API.
        var pagina = await repository.ConsultarAsync(
            politica,
            filtroInventario,
            cancellationToken);

        // 9. Converte os resultados internos para DTOs.
        // Estes DTOs são utilizados para devolver a resposta.
        var itens = pagina.Itens.Select(item => new ValidadeDto(
            item.LoteId,
            item.ArtigoId,
            item.NomeArtigo,
            item.ReferenciaLote,
            item.Validade,
            item.ArmazemId,
            item.LocalizacaoId,
            string.Empty, // Atenção: código da localização não preenchido.
            item.Unidade.ToString(),
            item.Quantidade,
            item.Expirado
        )).ToArray();

        // 10. Devolve a página com os alertas e os metadados.
        return new PaginaValidadesDto(
            itens,
            pagina.NumeroPagina,
            pagina.TamanhoPagina,
            pagina.Total,
            pagina.DataReferencia,
            pagina.AntecedenciaDias,
            pagina.IncluirExpirados,
            pagina.IncluirQuantidadeZero);
    }        
        
    //         Verifica se o número e o tamanho da página são válidos.
    private static void ValidarPaginacao(FiltroValidadesDto filtro)
    {
        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException(
                "Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }

        // Evita ultrapassar o limite de um inteiro
        // no cálculo da paginação.
        var registosIgnorados =
            (long)(filtro.NumeroPagina - 1) * filtro.TamanhoPagina;

        if (registosIgnorados > int.MaxValue)
        {
            throw new ArgumentException(
                "Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }
    }

    // Verifica que os IDs fornecidos são positivos.
    private static void ValidarIdentificadores(FiltroValidadesDto filtro)
    {
        if (filtro.ArmazemId is <= 0 ||
            filtro.LocalizacaoId is <= 0 ||
            filtro.ArtigoId is <= 0 ||
            filtro.LoteId is <= 0)
        {
            throw new ArgumentException(
                "Os identificadores devem ser positivos.");
        }
    }
}
