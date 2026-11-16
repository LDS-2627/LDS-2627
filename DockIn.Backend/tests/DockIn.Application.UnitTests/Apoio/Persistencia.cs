namespace DockIn.Application.UnitTests.Apoio;

internal static class Persistencia
{
    // Simula a materialização feita pela Infrastructure: o domínio não expõe o estado para escrita.
    public static T Com<T>(this T entidade, string propriedade, object? valor)
        where T : class
    {
        typeof(T).GetProperty(propriedade)!.SetValue(entidade, valor);
        return entidade;
    }

    public static T ComId<T>(this T entidade, long id)
        where T : class
    {
        return entidade.Com("Id", id);
    }
}
