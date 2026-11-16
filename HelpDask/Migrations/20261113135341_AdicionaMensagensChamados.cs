using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaMensagensChamados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MensagensChamados",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChamadoId = table.Column<int>(type: "integer", nullable: false),
                    AutorId = table.Column<string>(type: "text", nullable: false),
                    AutorNome = table.Column<string>(type: "text", nullable: false),
                    Conteudo = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    DataEnvio = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    IdEnvio = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MensagensChamados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MensagensChamados_AspNetUsers_AutorId",
                        column: x => x.AutorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MensagensChamados_Chamados_ChamadoId",
                        column: x => x.ChamadoId,
                        principalTable: "Chamados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MensagensChamados_AutorId",
                table: "MensagensChamados",
                column: "AutorId");

            migrationBuilder.CreateIndex(
                name: "IX_MensagensChamados_ChamadoId_AutorId_IdEnvio",
                table: "MensagensChamados",
                columns: new[] { "ChamadoId", "AutorId", "IdEnvio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MensagensChamados_ChamadoId_Id",
                table: "MensagensChamados",
                columns: new[] { "ChamadoId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MensagensChamados");
        }
    }
}
