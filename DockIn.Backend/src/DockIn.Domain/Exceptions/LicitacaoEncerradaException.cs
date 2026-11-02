namespace DockIn.Domain.Exceptions;

public sealed class LicitacaoEncerradaException() : InvalidOperationException("A licitação está encerrada.");