using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompletarEncerramentoLicitacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropUniqueConstraint(
                name: "ak_proposta_id_licitacao_id",
                schema: "public",
                table: "proposta");

            migrationBuilder.RenameColumn(
                name: "encerrada_por",
                schema: "public",
                table: "licitacao",
                newName: "encerrada_por_id");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "data_encerramento",
                schema: "public",
                table: "licitacao",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "proposta_selecionada_id",
                schema: "public",
                table: "licitacao",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "justificacao_encerramento",
                schema: "public",
                table: "licitacao",
                type: "text",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "ak_propostas_id_licitacao_id",
                schema: "public",
                table: "proposta",
                columns: new[] { "id", "licitacao_id" });

            migrationBuilder.CreateIndex(
                name: "ix_licitacao_encerrada_por_id",
                schema: "public",
                table: "licitacao",
                column: "encerrada_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_licitacao_proposta_selecionada_id_id",
                schema: "public",
                table: "licitacao",
                columns: new[] { "proposta_selecionada_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_licitacao_propostas_proposta_selecionada_id_id",
                schema: "public",
                table: "licitacao",
                columns: new[] { "proposta_selecionada_id", "id" },
                principalSchema: "public",
                principalTable: "proposta",
                principalColumns: new[] { "id", "licitacao_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_licitacao_utilizadores_encerrada_por_id",
                schema: "public",
                table: "licitacao",
                column: "encerrada_por_id",
                principalSchema: "public",
                principalTable: "utilizador",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_licitacao_propostas_proposta_selecionada_id_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropForeignKey(
                name: "fk_licitacao_utilizadores_encerrada_por_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_propostas_id_licitacao_id",
                schema: "public",
                table: "proposta");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_encerrada_por_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_proposta_selecionada_id_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropColumn(
                name: "data_encerramento",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropColumn(
                name: "proposta_selecionada_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropColumn(
                name: "justificacao_encerramento",
                schema: "public",
                table: "licitacao");

            migrationBuilder.RenameColumn(
                name: "encerrada_por_id",
                schema: "public",
                table: "licitacao",
                newName: "encerrada_por");

            migrationBuilder.AddUniqueConstraint(
                name: "ak_proposta_id_licitacao_id",
                schema: "public",
                table: "proposta",
                columns: new[] { "id", "licitacao_id" });
        }
    }
}
