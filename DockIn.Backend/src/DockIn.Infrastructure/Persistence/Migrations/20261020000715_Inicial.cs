using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "armazem",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "text", nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_armazem", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "artigo",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    unidade_codigo = table.Column<string>(type: "text", nullable: false),
                    nivel_minimo_stock = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_artigo", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "utilizador",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email_normalizado = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    perfil = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_utilizador", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "localizacao",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    armazem_id = table.Column<long>(type: "bigint", nullable: false),
                    codigo = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    tipo = table.Column<string>(type: "text", nullable: false),
                    ativa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_localizacao", x => x.id);
                    table.UniqueConstraint("ak_localizacoes_id_armazem_id", x => new { x.id, x.armazem_id });
                    table.CheckConstraint("ck_localizacao_codigo", "length(btrim(codigo)) > 0");
                    table.CheckConstraint("ck_localizacao_tipo", "length(btrim(tipo)) > 0");
                    table.ForeignKey(
                        name: "fk_localizacao_armazem_armazem_id",
                        column: x => x.armazem_id,
                        principalSchema: "public",
                        principalTable: "armazem",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ligacao_localizacao",
                schema: "public",
                columns: table => new
                {
                    localizacao_a_id = table.Column<long>(type: "bigint", nullable: false),
                    localizacao_b_id = table.Column<long>(type: "bigint", nullable: false),
                    armazem_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ligacao_localizacao", x => new { x.localizacao_a_id, x.localizacao_b_id });
                    table.CheckConstraint("ck_ligacao_canonica", "localizacao_a_id < localizacao_b_id");
                    table.ForeignKey(
                        name: "fk_ligacao_localizacao_localizacoes_localizacao_a_id_armazem_id",
                        columns: x => new { x.localizacao_a_id, x.armazem_id },
                        principalSchema: "public",
                        principalTable: "localizacao",
                        principalColumns: new[] { "id", "armazem_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ligacao_localizacao_localizacoes_localizacao_b_id_armazem_id",
                        columns: x => new { x.localizacao_b_id, x.armazem_id },
                        principalSchema: "public",
                        principalTable: "localizacao",
                        principalColumns: new[] { "id", "armazem_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_artigo_nome",
                schema: "public",
                table: "artigo",
                column: "nome");

            migrationBuilder.CreateIndex(
                name: "ix_ligacao_localizacao_localizacao_a_id_armazem_id",
                schema: "public",
                table: "ligacao_localizacao",
                columns: new[] { "localizacao_a_id", "armazem_id" });

            migrationBuilder.CreateIndex(
                name: "ix_ligacao_localizacao_localizacao_b_id_armazem_id",
                schema: "public",
                table: "ligacao_localizacao",
                columns: new[] { "localizacao_b_id", "armazem_id" });

            migrationBuilder.CreateIndex(
                name: "ix_localizacao_armazem_id_codigo",
                schema: "public",
                table: "localizacao",
                columns: new[] { "armazem_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_utilizador_email_normalizado",
                schema: "public",
                table: "utilizador",
                column: "email_normalizado",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artigo",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ligacao_localizacao",
                schema: "public");

            migrationBuilder.DropTable(
                name: "utilizador",
                schema: "public");

            migrationBuilder.DropTable(
                name: "localizacao",
                schema: "public");

            migrationBuilder.DropTable(
                name: "armazem",
                schema: "public");
        }
    }
}
