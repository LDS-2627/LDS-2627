using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CriarLicitacoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "licitacao",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    artigo_id = table.Column<long>(type: "bigint", nullable: false),
                    quantidade_pretendida = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    criada_por_id = table.Column<long>(type: "bigint", nullable: false),
                    data_criacao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    prazo_submissao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    estado = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_licitacao", x => x.id);
                    table.CheckConstraint("ck_licitacao_estado", "estado IN ('Aberto', 'Encerrado')");
                    table.CheckConstraint("ck_licitacao_prazo_submissao", "prazo_submissao > data_criacao");
                    table.CheckConstraint("ck_licitacao_quantidade_pretendida", "quantidade_pretendida > 0 AND quantidade_pretendida < 1000000000000000");
                    table.ForeignKey(
                        name: "fk_licitacao_artigo_artigo_id",
                        column: x => x.artigo_id,
                        principalSchema: "public",
                        principalTable: "artigo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_licitacao_utilizadores_criada_por_id",
                        column: x => x.criada_por_id,
                        principalSchema: "public",
                        principalTable: "utilizador",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_licitacao_artigo_id",
                schema: "public",
                table: "licitacao",
                column: "artigo_id");

            migrationBuilder.CreateIndex(
                name: "ix_licitacao_criada_por_id",
                schema: "public",
                table: "licitacao",
                column: "criada_por_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "licitacao",
                schema: "public");

        }
    }
}
