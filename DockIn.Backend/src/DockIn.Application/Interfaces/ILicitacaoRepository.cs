namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<ITransacaoLicitacao> IniciarAsync();
}