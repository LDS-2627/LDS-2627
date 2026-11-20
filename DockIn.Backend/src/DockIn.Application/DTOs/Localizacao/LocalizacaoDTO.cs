namespace DockIn.Application.DTOs.Localizacao;

public record LocalizacaoDTO(long LocalizacaoId, long ArmazemId, string Codigo, string Tipo, bool Ativo);
