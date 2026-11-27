using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HelpDask.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaFuncaoRegistrarLeituraChamado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE FUNCTION registrar_leitura_chamado(
                    p_chamado_id integer,
                    p_usuario_id text,
                    p_mensagem_publica_id bigint,
                    p_nota_interna_id bigint
                )
                RETURNS void
                LANGUAGE sql
                AS $funcao$
                    INSERT INTO "LeituraChamados" AS leitura
                        ("ChamadoId", "UsuarioId",
                         "UltimaMensagemPublicaId", "UltimaNotaInternaId",
                         "DataLeitura")
                    VALUES
                        (p_chamado_id, p_usuario_id,
                         p_mensagem_publica_id, p_nota_interna_id,
                         statement_timestamp())
                    ON CONFLICT ("ChamadoId", "UsuarioId")
                    DO UPDATE SET
                        "UltimaMensagemPublicaId" = GREATEST(
                            leitura."UltimaMensagemPublicaId",
                            EXCLUDED."UltimaMensagemPublicaId"),
                        "UltimaNotaInternaId" = GREATEST(
                            leitura."UltimaNotaInternaId",
                            EXCLUDED."UltimaNotaInternaId"),
                        "DataLeitura" = EXCLUDED."DataLeitura"
                    WHERE
                        EXCLUDED."UltimaMensagemPublicaId"
                            > leitura."UltimaMensagemPublicaId"
                        OR EXCLUDED."UltimaNotaInternaId"
                            > leitura."UltimaNotaInternaId";
                $funcao$;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP FUNCTION registrar_leitura_chamado(integer, text, bigint, bigint);
                """);
        }
    }
}
