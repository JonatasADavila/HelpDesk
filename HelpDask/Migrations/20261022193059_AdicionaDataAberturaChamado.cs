using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaDataAberturaChamado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DataAbertura",
                table: "Chamados",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DataAbertura",
                table: "Chamados");
        }
    }
}
