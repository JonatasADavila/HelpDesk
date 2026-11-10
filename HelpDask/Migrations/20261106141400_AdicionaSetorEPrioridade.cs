using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaSetorEPrioridade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Prioridade",
                table: "Chamados",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SetorId",
                table: "Chamados",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SetorId",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Setores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Setores", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_SetorId",
                table: "Chamados",
                column: "SetorId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_SetorId",
                table: "AspNetUsers",
                column: "SetorId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Setores_SetorId",
                table: "AspNetUsers",
                column: "SetorId",
                principalTable: "Setores",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_Setores_SetorId",
                table: "Chamados",
                column: "SetorId",
                principalTable: "Setores",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Setores_SetorId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_Setores_SetorId",
                table: "Chamados");

            migrationBuilder.DropTable(
                name: "Setores");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_SetorId",
                table: "Chamados");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_SetorId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Prioridade",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "SetorId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "SetorId",
                table: "AspNetUsers");
        }
    }
}
