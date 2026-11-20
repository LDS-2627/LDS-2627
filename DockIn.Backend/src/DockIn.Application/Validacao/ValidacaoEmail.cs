namespace DockIn.Application.Validacao;

/// <summary>
/// Verificação do formato do email feita na Application, para valer em qualquer adaptador.
/// Segue a mesma regra do atributo EmailAddress da Api: um único '@', que não pode estar
/// no início nem no fim, e sem quebras de linha.
/// </summary>
public static class ValidacaoEmail
{
    public static bool TemFormatoValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Contains('\r') || email.Contains('\n'))
        {
            return false;
        }

        var arroba = email.IndexOf('@');

        return arroba > 0 && arroba == email.LastIndexOf('@') && arroba < email.Length - 1;
    }
}
