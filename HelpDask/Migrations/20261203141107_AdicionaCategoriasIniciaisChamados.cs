using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaCategoriasIniciaisChamados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "CategoriasChamados" ("Nome")
                VALUES
                    ('Acesso e contas'),
                    ('Equipamentos'),
                    ('Impressoras'),
                    ('Internet e rede'),
                    ('Sistemas e aplicativos'),
                    ('Outros');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "CategoriasChamados"
                WHERE "Nome" IN (
                    'Acesso e contas',
                    'Equipamentos',
                    'Impressoras',
                    'Internet e rede',
                    'Sistemas e aplicativos',
                    'Outros'
                );
                """);
        }
    }
}
