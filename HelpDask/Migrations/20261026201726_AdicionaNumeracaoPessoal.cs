using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaNumeracaoPessoal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Chamados_SolicitanteId",
                table: "Chamados");

            migrationBuilder.AddColumn<int>(
                name: "NumeroPessoal",
                table: "Chamados",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContadoresChamados",
                columns: table => new
                {
                    SolicitanteId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UltimoNumero = table.Column<int>(type: "int", nullable: false),
                    Versao = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContadoresChamados", x => x.SolicitanteId);
                    table.ForeignKey(
                        name: "FK_ContadoresChamados_AspNetUsers_SolicitanteId",
                        column: x => x.SolicitanteId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(@"
    ;WITH ChamadosNumerados AS
    (
        SELECT
            Id,
            ROW_NUMBER() OVER (
                PARTITION BY SolicitanteId
                ORDER BY Id
            ) AS Numero
        FROM Chamados
        WHERE SolicitanteId IS NOT NULL
    )
    UPDATE chamados
    SET NumeroPessoal = CAST(numerados.Numero AS int)
    FROM Chamados AS chamados
    INNER JOIN ChamadosNumerados AS numerados
        ON numerados.Id = chamados.Id;

    INSERT INTO ContadoresChamados
        (SolicitanteId, UltimoNumero, Versao)
    SELECT
        SolicitanteId,
        MAX(NumeroPessoal),
        NEWID()
    FROM Chamados
    WHERE SolicitanteId IS NOT NULL
    GROUP BY SolicitanteId;
");

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_SolicitanteId_NumeroPessoal",
                table: "Chamados",
                columns: new[] { "SolicitanteId", "NumeroPessoal" },
                unique: true,
                filter: "[SolicitanteId] IS NOT NULL AND [NumeroPessoal] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContadoresChamados");

            migrationBuilder.DropIndex(
                name: "IX_Chamados_SolicitanteId_NumeroPessoal",
                table: "Chamados");

            migrationBuilder.DropColumn(
                name: "NumeroPessoal",
                table: "Chamados");

            migrationBuilder.CreateIndex(
                name: "IX_Chamados_SolicitanteId",
                table: "Chamados",
                column: "SolicitanteId");
        }
    }
}
