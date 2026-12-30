using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class Carros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "carros",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    locadora_id = table.Column<Guid>(type: "uuid", nullable: false),
                    placa = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    modelo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ano = table.Column<int>(type: "integer", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categorias_uber = table.Column<List<string>>(type: "text[]", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_carros", x => x.id);
                    table.CheckConstraint("ck_carros_categorias_uber", "categorias_uber <@ ARRAY['X', 'COMFORT', 'BLACK']::text[]");
                    table.ForeignKey(
                        name: "fk_carros_categorias_preco_categoria_id",
                        column: x => x.categoria_id,
                        principalTable: "categorias_preco",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_carros_locadoras_locadora_id",
                        column: x => x.locadora_id,
                        principalTable: "locadoras",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_carros_categoria_id",
                table: "carros",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "ix_carros_locadora_id_placa",
                table: "carros",
                columns: new[] { "locadora_id", "placa" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "carros");
        }
    }
}
