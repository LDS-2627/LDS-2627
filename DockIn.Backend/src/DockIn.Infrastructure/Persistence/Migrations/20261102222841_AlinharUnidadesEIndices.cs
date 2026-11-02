using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlinharUnidadesEIndices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "unidade_medida",
                schema: "public",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "text", nullable: false),
                    casas_decimais = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unidade_medida", x => x.codigo);
                });

            migrationBuilder.InsertData(
                schema: "public",
                table: "unidade_medida",
                columns: new[] { "codigo", "casas_decimais" },
                columnTypes: new[] { "text", "smallint" },
                values: new object[,]
                {
                    { "Unidade", (short)0 },
                    { "Caixa", (short)0 },
                    { "Quilograma", (short)3 },
                    { "Litro", (short)3 }
                });

            migrationBuilder.AddForeignKey(
                name: "fk_artigo_unidade_medida_unidade_codigo",
                schema: "public",
                table: "artigo",
                column: "unidade_codigo",
                principalSchema: "public",
                principalTable: "unidade_medida",
                principalColumn: "codigo",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropIndex(
                name: "ix_stock_localizacao_lote_id",
                schema: "public",
                table: "stock_localizacao");

            migrationBuilder.DropIndex(
                name: "ix_proposta_licitacao_id_data_submissao_id",
                schema: "public",
                table: "proposta");

            migrationBuilder.DropIndex(
                name: "ix_proposta_licitador_id_data_submissao_id",
                schema: "public",
                table: "proposta");

            migrationBuilder.DropIndex(
                name: "ix_operacao_stock_stock_localizacao_id",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.DropIndex(
                name: "ix_operacao_stock_utilizador",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.DropIndex(
                name: "ix_lote_armazem_id",
                schema: "public",
                table: "lote");

            migrationBuilder.DropIndex(
                name: "ix_ligacao_localizacao_localizacao_a_id_armazem_id",
                schema: "public",
                table: "ligacao_localizacao");

            migrationBuilder.DropIndex(
                name: "ix_ligacao_localizacao_localizacao_b_id_armazem_id",
                schema: "public",
                table: "ligacao_localizacao");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_artigo_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_criada_por_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_encerrada_por_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropIndex(
                name: "ix_licitacao_proposta_selecionada_id_id",
                schema: "public",
                table: "licitacao");

            migrationBuilder.DropIndex(
                name: "ix_artigo_nome",
                schema: "public",
                table: "artigo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_artigo_unidade_medida_unidade_codigo",
                schema: "public",
                table: "artigo");

            migrationBuilder.DropTable(
                name: "unidade_medida",
                schema: "public");

            migrationBuilder.CreateIndex(
                name: "ix_stock_localizacao_lote_id",
                schema: "public",
                table: "stock_localizacao",
                column: "lote_id");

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

            migrationBuilder.CreateIndex(
                name: "ix_operacao_stock_stock_localizacao_id",
                schema: "public",
                table: "operacao_stock",
                column: "stock_localizacao_id");

            migrationBuilder.CreateIndex(
                name: "ix_operacao_stock_utilizador",
                schema: "public",
                table: "operacao_stock",
                column: "utilizador_id");

            migrationBuilder.CreateIndex(
                name: "ix_lote_armazem_id",
                schema: "public",
                table: "lote",
                column: "armazem_id");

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
                name: "ix_licitacao_artigo_id",
                schema: "public",
                table: "licitacao",
                column: "artigo_id");

            migrationBuilder.CreateIndex(
                name: "ix_licitacao_criada_por_id",
                schema: "public",
                table: "licitacao",
                column: "criada_por_id");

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

            migrationBuilder.CreateIndex(
                name: "ix_artigo_nome",
                schema: "public",
                table: "artigo",
                column: "nome");
        }
    }
}
