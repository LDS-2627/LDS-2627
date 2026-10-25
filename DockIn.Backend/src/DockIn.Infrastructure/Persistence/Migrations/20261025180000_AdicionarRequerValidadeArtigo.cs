using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DockIn.Infrastructure.Persistence.Migrations;

public partial class AdicionarRequerValidadeArtigo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "requer_validade",
            schema: "public",
            table: "artigo",
            type: "boolean",
            nullable: true);

        // Mantém o comportamento dos artigos existentes sem definir um default para novos artigos.
        migrationBuilder.Sql("UPDATE public.artigo SET requer_validade = false;");

        migrationBuilder.AlterColumn<bool>(
            name: "requer_validade",
            schema: "public",
            table: "artigo",
            type: "boolean",
            nullable: false,
            oldClrType: typeof(bool),
            oldType: "boolean",
            oldNullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "requer_validade",
            schema: "public",
            table: "artigo");
    }
}
