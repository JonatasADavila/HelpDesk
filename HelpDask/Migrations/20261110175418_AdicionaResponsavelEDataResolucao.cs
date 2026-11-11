using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaResponsavelEDataResolucao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DataResolucao",
                table: "Chamados",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsavelId",
                table: "Chamados",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_ResponsavelId",
                table: "Chamados",
                column: "ResponsavelId");

            migrationBuilder.AddForeignKey(
                name: "FK_Chamados_AspNetUsers_ResponsavelId",
                table: "Chamados",
                column: "ResponsavelId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Chamados_AspNetUsers_ResponsavelId",
                table: "Chamados");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_ResponsavelId",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "DataResolucao",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "ResponsavelId",
                table: "Chamados");
        }
    }
}
