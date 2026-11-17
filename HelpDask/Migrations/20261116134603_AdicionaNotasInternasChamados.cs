using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaNotasInternasChamados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NotaInterna",
                table: "MensagensChamados",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotaInterna",
                table: "MensagensChamados");
        }
    }
}
