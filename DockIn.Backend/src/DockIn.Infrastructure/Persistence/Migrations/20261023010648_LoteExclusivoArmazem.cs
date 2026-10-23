using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LoteExclusivoArmazem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "armazem_id",
                schema: "public",
                table: "lote",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "ix_lote_armazem_id",
                schema: "public",
                table: "lote",
                column: "armazem_id");

            migrationBuilder.AddForeignKey(
                name: "fk_lote_armazem_armazem_id",
                schema: "public",
                table: "lote",
                column: "armazem_id",
                principalSchema: "public",
                principalTable: "armazem",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_lote_armazem_armazem_id",
                schema: "public",
                table: "lote");

            migrationBuilder.DropIndex(
                name: "ix_lote_armazem_id",
                schema: "public",
                table: "lote");

            migrationBuilder.DropColumn(
                name: "armazem_id",
                schema: "public",
                table: "lote");
        }
    }
}
