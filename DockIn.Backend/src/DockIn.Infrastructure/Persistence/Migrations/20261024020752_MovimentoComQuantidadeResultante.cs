using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    // A tabela operacao_stock já existe (CriarEntradasStock): em vez de a criar, passa a guardar só a
    // quantidade resultante (decisão do grupo, PS/DA v05 F012-F014), preservando os movimentos existentes.
    public partial class MovimentoComQuantidadeResultante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "quantidade_resultante",
                schema: "public",
                table: "operacao_stock",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("UPDATE public.operacao_stock SET quantidade_resultante = quantidade_nova;");

            migrationBuilder.AlterColumn<decimal>(
                name: "quantidade_resultante",
                schema: "public",
                table: "operacao_stock",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,3)",
                oldPrecision: 18,
                oldScale: 3,
                oldDefaultValue: 0m);

            migrationBuilder.DropColumn(
                name: "quantidade_anterior",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.DropColumn(
                name: "quantidade_nova",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.AddCheckConstraint(
                name: "operacao_stock_quantidade_resultante_check",
                schema: "public",
                table: "operacao_stock",
                sql: "quantidade_resultante >= 0");

            migrationBuilder.CreateIndex(
                name: "ix_operacao_stock_stock_localizacao_id",
                schema: "public",
                table: "operacao_stock",
                column: "stock_localizacao_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_operacao_stock_stock_localizacao_id",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.DropCheckConstraint(
                name: "operacao_stock_quantidade_resultante_check",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.AddColumn<decimal>(
                name: "quantidade_anterior",
                schema: "public",
                table: "operacao_stock",
                type: "numeric(18,3)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "quantidade_nova",
                schema: "public",
                table: "operacao_stock",
                type: "numeric(18,3)",
                nullable: false,
                defaultValue: 0m);

            // A quantidade anterior não é conhecida: aproxima-se pela resultante.
            migrationBuilder.Sql(
                "UPDATE public.operacao_stock SET quantidade_nova = quantidade_resultante, quantidade_anterior = quantidade_resultante;");

            migrationBuilder.DropColumn(
                name: "quantidade_resultante",
                schema: "public",
                table: "operacao_stock");

            migrationBuilder.AddCheckConstraint(
                name: "operacao_stock_quantidade_anterior_check",
                schema: "public",
                table: "operacao_stock",
                sql: "quantidade_anterior >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "operacao_stock_quantidade_nova_check",
                schema: "public",
                table: "operacao_stock",
                sql: "quantidade_nova >= 0");
        }
    }
}
