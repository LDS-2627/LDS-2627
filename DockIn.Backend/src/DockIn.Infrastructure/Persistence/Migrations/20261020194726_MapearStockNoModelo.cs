using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    // Baseline: lote e stock_localizacao passam a ser geridas pelo EF. As tabelas, chaves, FKs e checks
    // já existem desde a CriarEntradasStock; só falta o índice da FK lote_id que o modelo EF declara.
    /// <inheritdoc />
    public partial class MapearStockNoModelo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_stock_localizacao_lote_id",
                schema: "public",
                table: "stock_localizacao",
                column: "lote_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_stock_localizacao_lote_id",
                schema: "public",
                table: "stock_localizacao");
        }
    }
}
