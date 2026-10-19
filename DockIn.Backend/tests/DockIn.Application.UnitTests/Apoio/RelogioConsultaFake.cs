namespace DockIn.Application.UnitTests.Apoio;

internal class RelogioConsultaFake : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);
}
