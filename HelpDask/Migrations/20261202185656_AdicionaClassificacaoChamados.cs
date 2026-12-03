using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaClassificacaoChamados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CategoriaId",
                table: "Chamados",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Impacto",
                table: "Chamados",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Urgencia",
                table: "Chamados",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CategoriasChamados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasChamados", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_CategoriaId",
                table: "Chamados",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasChamados_Nome",
                table: "CategoriasChamados",
                column: "Nome",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_CategoriasChamados_CategoriaId",
                table: "Chamados",
                column: "CategoriaId",
                principalTable: "CategoriasChamados",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_CategoriasChamados_CategoriaId",
                table: "Chamados");

            migrationBuilder.DropTable(
                name: "CategoriasChamados");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_CategoriaId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "CategoriaId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "Impacto",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "Urgencia",
                table: "Chamados");
        }
    }
}
