using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class Categorias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categorias_preco",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    locadora_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    preco_km1250 = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    preco_km1500 = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    preco_livre = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categorias_preco", x => x.id);
                    table.CheckConstraint("ck_categorias_preco_precos_crescem", "0 < preco_km1250 AND preco_km1250 < preco_km1500 AND preco_km1500 < preco_livre");
                    table.ForeignKey(
                        name: "fk_categorias_preco_locadoras_locadora_id",
                        column: x => x.locadora_id,
                        principalTable: "locadoras",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_categorias_preco_locadora_id",
                table: "categorias_preco",
                column: "locadora_id");

            // o EF Core não mapeia índice por expressão, por isso ele é criado aqui e não aparece no modelo
            migrationBuilder.Sql("create unique index ix_categorias_preco_locadora_nome on categorias_preco (locadora_id, lower(nome));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("drop index ix_categorias_preco_locadora_nome;");

            migrationBuilder.DropTable(
                name: "categorias_preco");
        }
    }
}
