namespace DockIn.Application.Dtos.Existencias;

/// <summary>Identificação do alvo da consulta I024; não é uma entidade de gestão.</summary>
public record IdentificacaoConsultaDto(
    long LocalizacaoId,
    long ArmazemId,
    string Codigo,
    string Tipo,
    bool Ativa);