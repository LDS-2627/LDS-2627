namespace DockIn.Api.Erros;

public sealed record Problema(string Codigo, string Mensagem, string TraceId, object? Erros = null);
