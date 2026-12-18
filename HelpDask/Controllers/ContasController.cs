using HelpDask.Data;
using HelpDask.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HelpDask.Contracts;
using HelpDask.Models;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/contas")]
    [Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
    public class ContasController : ControllerBase
    {
        private readonly HelpDaskContext _context;
        private readonly UserManager<Usuario> _usuarios;

        public ContasController(
            HelpDaskContext context,
            UserManager<Usuario> usuarios)
        {
            _context = context;
            _usuarios = usuarios;
        }

        [HttpGet("setores")]
        [Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
        public async Task<IActionResult> ListarSetores()
        {
            var setores = await _context.Setores
                .AsNoTracking()
                .OrderBy(setor => setor.Nome)
                .ThenBy(setor => setor.Id)
                .Select(setor => new { setor.Id, setor.Nome })
                .ToListAsync(HttpContext.RequestAborted);

            return Ok(setores);
        }

        [HttpPost]
        [Authorize(Roles = PerfisAcesso.Principal)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Criar([FromBody] CriarContaRequest dados)
        {
            if (dados.Perfil != PerfisAcesso.Funcionario &&
                dados.Perfil != PerfisAcesso.Administrador)
            {
                return BadRequest(new { mensagem = "Selecione um perfil permitido." });
            }

            var cancelamento = HttpContext.RequestAborted;

            if (dados.SetorId is int setorId &&
                !await _context.Setores.AnyAsync(setor => setor.Id == setorId, cancelamento))
            {
                return BadRequest(new { mensagem = "O setor selecionado não existe." });
            }

            var email = dados.Email.Trim();
            var usuario = new Usuario
            {
                NomeCompleto = dados.NomeCompleto.Trim(),
                UserName = email,
                Email = email,
                SetorId = dados.SetorId
            };

            await using var transacao =
                await _context.Database.BeginTransactionAsync(cancelamento);

            try
            {
                var criacao = await _usuarios.CreateAsync(usuario, dados.Senha);

                if (!criacao.Succeeded)
                {
                    if (criacao.Errors.Any(erro =>
                        erro.Code is "DuplicateEmail" or "DuplicateUserName"))
                    {
                        return Conflict(new { mensagem = "Já existe uma conta com esse e-mail." });
                    }

                    return BadRequest(new
                    {
                        mensagem = "Confira os dados da conta.",
                        erros = criacao.Errors.Select(erro => erro.Description).ToArray()
                    });
                }

                var associacao = await _usuarios.AddToRoleAsync(usuario, dados.Perfil);
                if (!associacao.Succeeded)
                {
                    return StatusCode(500, new
                    {
                        mensagem = "Não foi possível associar o perfil à conta."
                    });
                }

                await transacao.CommitAsync(cancelamento);

                return StatusCode(201, new { usuario.Id });
            }
            catch (DbUpdateException falha) when (
                falha.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "UserNameIndex"
                })
            {
                return Conflict(new { mensagem = "Já existe uma conta com esse e-mail." });
            }
        }

        [HttpPut("{id}")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = PerfisAcesso.Principal + "," + PerfisAcesso.Administrador)]
        public async Task<IActionResult> Editar(
    string id,
    [FromBody] EditarContaRequest dados)
        {
            var usuario = await _usuarios.FindByIdAsync(id);
            if (usuario is null)
                return NotFound(new { mensagem = "Conta não encontrada." });

            if (await _usuarios.IsInRoleAsync(usuario, PerfisAcesso.Principal))
            {
                return BadRequest(new
                {
                    mensagem = "A conta principal está protegida contra edição nesta tela."
                });
            }

            if (dados.SetorId is int setorId &&
                !await _context.Setores.AnyAsync(
                    setor => setor.Id == setorId, HttpContext.RequestAborted))
            {
                return BadRequest(new { mensagem = "O setor selecionado não existe." });
            }

            var email = dados.Email.Trim();
            var mudouEmail = !string.Equals(usuario.Email, email, StringComparison.Ordinal);

            usuario.NomeCompleto = dados.NomeCompleto.Trim();
            usuario.SetorId = dados.SetorId;

            var mudouStatus = dados.Ativa.HasValue && usuario.Ativa != dados.Ativa.Value;

            if (dados.Ativa.HasValue)
            {
                usuario.Ativa = dados.Ativa.Value;
            }

            if (mudouEmail)
            {
                usuario.Email = email;
                usuario.UserName = email;
                usuario.EmailConfirmed = false;
            }

            try
            {
                var resultado = mudouEmail || mudouStatus
                    ? await _usuarios.UpdateSecurityStampAsync(usuario)
                    : await _usuarios.UpdateAsync(usuario);

                if (resultado.Succeeded)
                    return NoContent();

                if (resultado.Errors.Any(erro =>
                    erro.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return Conflict(new { mensagem = "Já existe uma conta com esse e-mail." });
                }

                if (resultado.Errors.Any(erro => erro.Code == "ConcurrencyFailure"))
                {
                    return Conflict(new
                    {
                        mensagem = "A conta foi alterada em outra sessão. Atualize a lista e tente novamente."
                    });
                }

                return BadRequest(new
                {
                    mensagem = "Confira os dados da conta.",
                    erros = resultado.Errors.Select(erro => erro.Description).ToArray()
                });
            }
            catch (DbUpdateException falha) when (
                falha.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "UserNameIndex"
                })
            {
                return Conflict(new { mensagem = "Já existe uma conta com esse e-mail." });
            }
        }

        [HttpPost("{id}/redefinir-senha")]
        [Authorize(Roles = PerfisAcesso.Principal)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RedefinirSenha(
        string id,
        [FromBody] RedefinirSenhaContaRequest dados)
        {
            var usuario = await _usuarios.FindByIdAsync(id);
            if (usuario is null)
                return NotFound(new { mensagem = "Conta não encontrada." });

            if (await _usuarios.IsInRoleAsync(usuario, PerfisAcesso.Principal))
            {
                return BadRequest(new
                {
                    mensagem = "A senha da conta principal está protegida por esta rota."
                });
            }

            var token = await _usuarios.GeneratePasswordResetTokenAsync(usuario);

            usuario.AccessFailedCount = 0;
            usuario.LockoutEnd = null;

            var resultado = await _usuarios.ResetPasswordAsync(
                usuario, token, dados.NovaSenha);

            if (resultado.Succeeded)
                return NoContent();

            if (resultado.Errors.Any(erro => erro.Code == "ConcurrencyFailure"))
            {
                return Conflict(new
                {
                    mensagem = "A conta foi alterada em outra sessão. Atualize a lista e tente novamente."
                });
            }

            return BadRequest(new
            {
                mensagem = "Confira se a nova senha atende aos requisitos.",
                erros = resultado.Errors.Select(erro => erro.Description).ToArray()
            });
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var contas = await ConsultarContas(_context.Users
                    .OrderBy(usuario => usuario.NomeCompleto)
                    .ThenBy(usuario => usuario.Id))
                .ToListAsync(HttpContext.RequestAborted);

            return Ok(contas);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Obter(string id)
        {
            var conta = await ConsultarContas(_context.Users
                    .Where(usuario => usuario.Id == id))
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            return conta is null ? NotFound() : Ok(conta);
        }

        private IQueryable<ContaResumo> ConsultarContas(IQueryable<Usuario> usuarios)
        {
            return usuarios.AsNoTracking().Select(usuario => new ContaResumo(
                usuario.Id,
                usuario.NomeCompleto,
                usuario.Email!,
                usuario.SetorId,
                usuario.Ativa,
                usuario.Setor != null ? usuario.Setor.Nome : null,
                (from vinculo in _context.UserRoles
                 join perfil in _context.Roles on vinculo.RoleId equals perfil.Id
                 where vinculo.UserId == usuario.Id
                 orderby perfil.Name
                 select perfil.Name!).ToList()));
        }

        private sealed record ContaResumo(
            string Id,
            string NomeCompleto,
            string Email,
            int? SetorId,
            bool Ativa,
            string? Setor,
            List<string> Perfis);
    }
}