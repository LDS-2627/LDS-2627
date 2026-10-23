using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorrigirDefaultAtivoArmazens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "ativo",
                schema: "public",
                table: "armazem",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "ativo",
                schema: "public",
                table: "armazem",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);
        }
    }
}
