using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaDetalhesPerifericosContas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Detalhes_Armazenamento",
                table: "PerifericosContas",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_EnderecoMac",
                table: "PerifericosContas",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_Identificacao",
                table: "PerifericosContas",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_LoginComputador",
                table: "PerifericosContas",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_Memoria",
                table: "PerifericosContas",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_Modelo",
                table: "PerifericosContas",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_NomeComputador",
                table: "PerifericosContas",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_Processador",
                table: "PerifericosContas",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Detalhes_ProdutoId",
                table: "PerifericosContas",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Detalhes_Armazenamento",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_EnderecoMac",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_Identificacao",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_LoginComputador",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_Memoria",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_Modelo",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_NomeComputador",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_Processador",
                table: "PerifericosContas");

            migrationBuilder.DropColumn(
                name: "Detalhes_ProdutoId",
                table: "PerifericosContas");
        }
    }
}
