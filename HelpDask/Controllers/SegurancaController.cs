using HelpDask.Contracts;
using HelpDask.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HelpDask.Controllers
{
    [ApiController]
    [Route("api/seguranca")]
    public class SegurancaController : Controller
    {
        private readonly IAntiforgery _antiforgery;
        private readonly UserManager<Usuario> _usuarios;
        private readonly SignInManager<Usuario> _login;

        public SegurancaController(
            IAntiforgery antiforgery,
            UserManager<Usuario> usuarios,
            SignInManager<Usuario> login)
        {
            _antiforgery = antiforgery;
            _usuarios = usuarios;
            _login = login;
        }

        [HttpGet("csrf")]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public IActionResult ObterToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new
            {
                token = tokens.RequestToken
            });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Entrar(
            [FromBody] LoginRequest dados)
        {
            var usuario = await _usuarios.FindByEmailAsync(
                dados.Email.Trim());

            if (usuario is null || !usuario.Ativa)
            {
                return Unauthorized(new
                {
                    mensagem = "Não foi possível entrar. Confira suas credenciais ou tente mais tarde."
                });
            }

            var resultado = await _login.PasswordSignInAsync(
                usuario,
                dados.Senha,
                isPersistent: false,
                lockoutOnFailure: true);

            if (!resultado.Succeeded)
            {
                return Unauthorized(new
                {
                    mensagem = "Não foi possível entrar. Confira suas credenciais ou tente mais tarde."
                });
            }

            return Ok(new
            {
                usuario.NomeCompleto,
                usuario.Email
            });
        }

        [Authorize]
        [HttpGet("sessao")]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ObterSessao()
        {
            var usuario = await _usuarios.GetUserAsync(User);

            if (usuario is null)
            {
                return Unauthorized();
            }

            var perfis = await _usuarios.GetRolesAsync(usuario);

            return Ok(new
            {
                usuario.NomeCompleto,
                usuario.Email,
                Perfis = perfis
            });
        }

        [Authorize]
        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sair()
        {
            await _login.SignOutAsync();
            
            return NoContent(); 
        }
    }
}
