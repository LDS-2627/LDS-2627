using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CriarPropostas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "proposta",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    licitacao_id = table.Column<long>(type: "bigint", nullable: false),
                    licitador_id = table.Column<long>(type: "bigint", nullable: false),
                    valor_total = table.Column<decimal>(type: "numeric(17,2)", precision: 17, scale: 2, nullable: false),
                    prazo_entrega_dias = table.Column<int>(type: "integer", nullable: false),
                    data_submissao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_proposta", x => x.id);
                    table.UniqueConstraint("ak_proposta_id_licitacao_id", x => new { x.id, x.licitacao_id });
                    table.CheckConstraint("ck_proposta_prazo_entrega_dias", "prazo_entrega_dias > 0");
                    table.CheckConstraint("ck_proposta_valor_total", "valor_total > 0 AND valor_total < 1000000000000000");
                    table.ForeignKey(
                        name: "fk_proposta_licitacao_licitacao_id",
                        column: x => x.licitacao_id,
                        principalSchema: "public",
                        principalTable: "licitacao",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_proposta_utilizadores_licitador_id",
                        column: x => x.licitador_id,
                        principalSchema: "public",
                        principalTable: "utilizador",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_proposta_licitacao_id_data_submissao_id",
                schema: "public",
                table: "proposta",
                columns: new[] { "licitacao_id", "data_submissao", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_proposta_licitador_id_data_submissao_id",
                schema: "public",
                table: "proposta",
                columns: new[] { "licitador_id", "data_submissao", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "proposta",
                schema: "public");
        }
    }
}
