namespace DockIn.Application.Abstractions;

public interface ILicitacaoRepository
{
    Task<ITransacaoLicitacao> IniciarAsync();
}