namespace DockIn.Infrastructure.Repositories;

// Converte (página, tamanho) nos valores de Skip/Take sem overflow.
// A conta é feita em long: (int.MaxValue − 1) × 100 não cabe num int e, em int, daria a volta para negativo.
// Uma página para lá do total devolve Take(0) — página vazia, com o total correto — em vez de erro 500.
public static class Paginacao
{
    public static (int Saltar, int Tirar) Calcular(int numeroPagina, int tamanhoPagina, long total)
    {
        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (numeroPagina < 1 || tamanhoPagina < 1 || deslocamento >= total)
        {
            return (0, 0);
        }

        // Aqui deslocamento < total; só não cabe num int se houver mais de 2^31 registos.
        return (checked((int)deslocamento), tamanhoPagina);
    }
}
