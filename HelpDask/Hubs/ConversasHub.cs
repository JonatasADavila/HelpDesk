using System.Security.Claims;
using HelpDask.Data;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HelpDask.Hubs
{
    [Authorize(Roles =
        PerfisAcesso.Principal + "," +
        PerfisAcesso.Administrador + "," +
        PerfisAcesso.Funcionario)]
    public class ConversasHub : Hub
    {
        private readonly HelpDaskContext _context;

        public ConversasHub(HelpDaskContext context)
        {
            _context = context;
        }

        public static string GrupoPublico(int chamadoId)
            => $"chamado: {chamadoId}:publico";

        public static string GrupoInterno(int chamadoId)
            => $"chamado:{chamadoId} interno";

        public const string GrupoListaAdministradores = "lista: administradores";

        public override async Task OnConnectedAsync()
        {
            var usuario = Context.User;

            if (usuario?.IsInRole(PerfisAcesso.Principal) == true
                || usuario?.IsInRole(PerfisAcesso.Administrador) == true)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    GrupoListaAdministradores,
                    Context.ConnectionAborted);
            }

            await base.OnConnectedAsync();
        }

        public async Task<bool> Acompanhar(int chamadoId, bool meus = false)
        {
            var usuarioId = Context.User?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (String.IsNullOrWhiteSpace(usuarioId)) return false;

            if (meus && Context.User!.IsInRole(PerfisAcesso.Principal))
                return false;

            var administrador =
                Context.User!.IsInRole(PerfisAcesso.Principal)
                || Context.User.IsInRole(PerfisAcesso.Administrador);

            var visivel = await _context.Chamados
                 .AsNoTracking()
                 .AnyAsync(chamado =>
                     chamado.Id == chamadoId
                     && ((!meus && administrador)
                         || chamado.SolicitanteId == usuarioId),
                     Context.ConnectionAborted);

            if (!visivel) return false;

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GrupoPublico(chamadoId),
                Context.ConnectionAborted);

            if (administrador)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    GrupoInterno(chamadoId),
                    Context.ConnectionAborted);
            }

            return true;
        }
    }
}
