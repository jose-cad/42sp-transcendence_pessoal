using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class Historico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "historico_alteracoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    locadora_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entidade = table.Column<string>(type: "text", nullable: false),
                    entidade_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acao = table.Column<string>(type: "text", nullable: false),
                    campo = table.Column<string>(type: "text", nullable: true),
                    anterior = table.Column<string>(type: "text", nullable: true),
                    novo = table.Column<string>(type: "text", nullable: true),
                    operador_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operador_nome = table.Column<string>(type: "text", nullable: true),
                    em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    motivo = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_alteracoes", x => x.id);
                    table.CheckConstraint("ck_historico_alteracoes_acao", "acao IN ('CRIADO', 'ALTERADO', 'EXCLUIDO')");
                    table.ForeignKey(
                        name: "fk_historico_alteracoes_locadoras_locadora_id",
                        column: x => x.locadora_id,
                        principalTable: "locadoras",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_historico_alteracoes_locadora_id_entidade_entidade_id_em",
                table: "historico_alteracoes",
                columns: new[] { "locadora_id", "entidade", "entidade_id", "em" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historico_alteracoes");
        }
    }
}
