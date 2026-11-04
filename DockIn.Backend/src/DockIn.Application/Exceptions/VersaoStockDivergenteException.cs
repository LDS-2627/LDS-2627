namespace DockIn.Application.Exceptions;

public sealed class VersaoStockDivergenteException(string mensagem, Exception? innerException = null)
    : ConflitoException(mensagem, "VERSAO_STOCK_DIVERGENTE", innerException);
