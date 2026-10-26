using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AssociaChamadoAoSolicitante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SolicitanteId",
                table: "Chamados",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_SolicitanteId",
                table: "Chamados",
                column: "SolicitanteId");

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_AspNetUsers_SolicitanteId",
                table: "Chamados",
                column: "SolicitanteId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_AspNetUsers_SolicitanteId",
                table: "Chamados");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_SolicitanteId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "SolicitanteId",
                table: "Chamados");
        }
    }
}
