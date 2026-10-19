using DockIn.Domain.Models;
namespace Application.Tests.Apoio;

internal class Cenario
{
    public List<Localizacao> Localizacoes { get; } = new();
    public List<LigacaoLocalizacao> Ligacoes { get; } = new();
    public List<Armazem> Armazens { get; } = new() { new Armazem(1, "Porto"), new Armazem(2, "Lisboa"), new Armazem(3, "Fechado", ativo: false) };
    public LocalizacaoRepositoryFake Locais { get; }
    public LigacaoRepositoryFake Links { get; }
    public ArmazemRepositoryFake ArmazemRepo { get; }
    public LocalizacaoService LocalizacaoService { get; }
    public LigacaoService LigacaoService { get; }
    public Cenario()
    {
        Locais = new(this); Links = new(this); ArmazemRepo = new(this);
        LocalizacaoService = new(Locais, ArmazemRepo);
        LigacaoService = new(Links, Locais, ArmazemRepo);
    }
}
