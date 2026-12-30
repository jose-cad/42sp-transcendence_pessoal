using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class DadosLocadora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cnpj",
                table: "locadoras",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "endereco",
                table: "locadoras",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "semanas_caucao",
                table: "locadoras",
                type: "numeric(3,1)",
                precision: 3,
                scale: 1,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "locadoras",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddCheckConstraint(
                name: "ck_locadoras_semanas_caucao",
                table: "locadoras",
                sql: "semanas_caucao BETWEEN 1 AND 4 AND semanas_caucao * 2 = trunc(semanas_caucao * 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_locadoras_semanas_caucao",
                table: "locadoras");

            migrationBuilder.DropColumn(
                name: "cnpj",
                table: "locadoras");

            migrationBuilder.DropColumn(
                name: "endereco",
                table: "locadoras");

            migrationBuilder.DropColumn(
                name: "semanas_caucao",
                table: "locadoras");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "locadoras");
        }
    }
}
