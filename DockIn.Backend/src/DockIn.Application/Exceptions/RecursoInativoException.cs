namespace DockIn.Application.Exceptions;

public sealed class RecursoInativoException(string mensagem)
    : Exception(mensagem);