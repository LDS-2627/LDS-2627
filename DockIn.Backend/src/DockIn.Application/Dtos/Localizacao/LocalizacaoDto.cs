namespace DockIn.Application.Dtos.Localizacao;

public record LocalizacaoDto(long LocalizacaoId, long ArmazemId, string Codigo, string Tipo, bool Ativo);
