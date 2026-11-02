namespace DockIn.Domain.Exceptions;

public sealed class PrazoSubmissaoTerminadoException() : InvalidOperationException("O prazo de submissão terminou.");