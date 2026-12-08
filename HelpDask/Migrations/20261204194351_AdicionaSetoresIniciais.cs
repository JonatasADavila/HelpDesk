using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaSetoresIniciais : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "Setores" ("Nome")
                SELECT novo."Nome"
                FROM (VALUES
                    ('Teleagendamento'),
                    ('Comercial'),
                    ('Financeiro/RH'),
                    ('Diretoria')
                ) AS novo("Nome")
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM "Setores" existente
                    WHERE lower(btrim(existente."Nome")) = lower(novo."Nome")
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve os setores, pois contas e chamados podem estar vinculados a eles.
        }
    }
}
