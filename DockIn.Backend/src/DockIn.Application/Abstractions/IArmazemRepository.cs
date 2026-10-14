using DockIn.Domain.Entities;

namespace DockIn.Application.Abstractions
{
    public interface IArmazemRepository
    {
        Task<Armazem?> ObterArmazemPorId(long id);
        Task<IEnumerable<Armazem>?> ObterArmazemPaginado(int pagina, int tamanho = 5);
        Task CriarArmazem(Armazem armazem);
        void RemoverArmazem(Armazem armazem);
        Task GuardarAlteracoes();
    }
}