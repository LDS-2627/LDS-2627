namespace Application.Tests;

internal static class Persistencia
{
    // Simula a materialização feita pela Infrastructure: o domínio não expõe o Id para escrita.
    public static T ComId<T>(this T entidade, long id)
        where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entidade, id);
        return entidade;
    }
}
