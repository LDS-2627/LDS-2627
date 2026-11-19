using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class EntradaStockService : IEntradaStockService
{
    private readonly IInventarioRepository _inventarioRepository;
    private readonly IAutorizacao _autorizacao;
    private readonly TimeProvider _relogio;

    public EntradaStockService(IInventarioRepository inventarioRepository, IAutorizacao autorizacao,
        TimeProvider relogio)
    {
        _inventarioRepository = inventarioRepository;
        _autorizacao = autorizacao;
        _relogio = relogio;
    }

    public async Task<MovimentoStockDTO> RegistarAsync(RegistarEntradaStockDTO pedido)
    {
        long operadorId = _autorizacao.ExigirOperadorMobile();

        if (pedido == null)
        {
            throw new ArgumentNullException(nameof(pedido));
        }

        if ((pedido.LoteId == null) == (pedido.NovoLote == null))
        {
            throw new PedidoInvalidoException("Indique loteId ou novoLote, exclusivamente.");
        }

        Localizacao? localizacao = await _inventarioRepository.ObterLocalizacaoAsync(pedido.LocalizacaoId);
        if (localizacao == null)
        {
            throw new KeyNotFoundException("Localização não encontrada.");
        }

        Armazem? armazem = await _inventarioRepository.ObterArmazemAsync(localizacao.ArmazemId);
        if (armazem == null)
        {
            throw new KeyNotFoundException("Armazém não encontrado.");
        }

        ValidarDestino(armazem, localizacao);

        DateTimeOffset agora = _relogio.GetUtcNow();
        Lote lote;
        Artigo artigo;

        if (pedido.LoteId != null)
        {
            Lote? existente = await _inventarioRepository.ObterLoteAsync(pedido.LoteId.Value);
            if (existente == null)
            {
                throw new KeyNotFoundException("Lote não encontrado.");
            }

            if (existente.ArmazemId != localizacao.ArmazemId)
            {
                throw new PedidoInvalidoException("A localização não pertence ao armazém do lote.");
            }

            lote = existente;
            artigo = await ObterArtigoAtivoAsync(existente.ArtigoId);
        }
        else
        {
            NovoLoteEntradaDTO novoLote = pedido.NovoLote!;
            artigo = await ObterArtigoAtivoAsync(novoLote.ArtigoId);

            try
            {
                lote = Lote.Criar(artigo,
                    armazem,
                    novoLote.Referencia,
                    novoLote.Validade,
                    DateOnly.FromDateTime(agora.UtcDateTime));
            }
            catch (ArgumentException exception)
            {
                throw new PedidoInvalidoException(exception.Message);
            }
            catch (DomainException exception)
            {
                throw new PedidoInvalidoException(exception.Message);
            }

            _inventarioRepository.AdicionarLote(lote);
        }

        StockLocalizacao stock = await _inventarioRepository.GarantirStockComQuantidadeZeroAsync(localizacao, lote);

        OperacaoStock movimento;
        try
        {
            movimento = stock.RegistarEntrada(pedido.Quantidade, lote, artigo, operadorId, agora);
        }
        catch (ArgumentException exception)
        {
            throw new PedidoInvalidoException(exception.Message);
        }

        _inventarioRepository.AdicionarMovimento(movimento);
        await _inventarioRepository.GuardarAsync();

        return movimento.ParaDTO();
    }

    public async Task<MovimentoStockDTO> ObterAsync(long id)
    {
        long userId = _autorizacao.ExigirOperadorMobile();

        OperacaoStock? operacao = await _inventarioRepository.ObterMovimentoAsync(id, userId);
        if (operacao == null)
        {
            throw new KeyNotFoundException("Movimento não existe");
        }

        return operacao.ParaDTO();
    }

    private async Task<Artigo> ObterArtigoAtivoAsync(long artigoId)
    {
        Artigo? artigo = await _inventarioRepository.ObterArtigoAsync(artigoId);
        if (artigo == null)
        {
            throw new KeyNotFoundException("Artigo não encontrado.");
        }

        if (!artigo.Ativo)
        {
            throw new RecursoInativoException("Artigo inativo.");
        }

        return artigo;
    }

    private static void ValidarDestino(Armazem armazem, Localizacao localizacao)
    {
        if (!armazem.Ativo)
        {
            throw new RecursoInativoException("Armazém inativo.");
        }

        if (!localizacao.Ativo)
        {
            throw new RecursoInativoException("Localização inativa.");
        }
    }
}
