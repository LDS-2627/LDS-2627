namespace DockIn.Application.DTOs.Existencias;

/// <summary>Identificação do alvo da consulta I024; não é uma entidade de gestão.</summary>
public record IdentificacaoConsultaDTO(
    long LocalizacaoId,
    long ArmazemId,
    string Codigo,
    string Tipo,
    bool Ativa);