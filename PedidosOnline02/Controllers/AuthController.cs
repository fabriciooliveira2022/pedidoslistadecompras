using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;
using PedidosOnline02.Models;
using System.Security.Claims;

namespace PedidosOnline02.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // LOGIN (GET)
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // =========================
        // LOGIN (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string email, string senha, string returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                ModelState.AddModelError("", "Informe e-mail e senha.");
                return View();
            }

            email = email.Trim().ToLower();

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == email &&
                    u.Ativo
                );

            if (usuario == null)
            {
                ModelState.AddModelError("", "Usuário ou senha inválidos.");
                return View();
            }

            bool senhaOk = BCrypt.Net.BCrypt.Verify(senha, usuario.SenhaHash);

            if (!senhaOk)
            {
                ModelState.AddModelError("", "Usuário ou senha inválidos.");
                return View();
            }

            // =========================
            // 🔹 CLAIMS CORRETOS
            // =========================
            var claims = new List<Claim>
            {
                new Claim("Id", usuario.Id.ToString()),                 // para PermissaoAttribute
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()), // ESSENCIAL
                new Claim(ClaimTypes.Name, usuario.Nome),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Perfil)             // "Administrador" ou "Usuario"
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity)
            );

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Dashboard");
        }

        // =========================
        // LOGOUT
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Login");
        }

        // =========================
        // ESQUECEU SENHA
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult EsqueceuSenha()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> EsqueceuSenha(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("", "Informe o e-mail.");
                return View();
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == email && u.Ativo);

            if (usuario == null)
            {
                ModelState.AddModelError("", "E-mail não encontrado.");
                return View();
            }

            usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword("123456");
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Senha redefinida para 123456. Altere após o login.";
            return RedirectToAction("Login");
        }

        // =========================
        // CRIAR USUÁRIO
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult CriarUsuario()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> CriarUsuario(
            string nome,
            string email,
            string senha,
            bool atribuirAdmin = false)
        {
            if (string.IsNullOrWhiteSpace(nome) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(senha))
            {
                ModelState.AddModelError("", "Preencha todos os campos.");
                return View();
            }

            email = email.Trim().ToLower();

            if (await _context.Usuarios.AnyAsync(u => u.Email.ToLower() == email))
            {
                ModelState.AddModelError("", "E-mail já cadastrado.");
                return View();
            }

            var perfil = "Usuario";

            // Primeiro usuário = Administrador
            if (!await _context.Usuarios.AnyAsync())
            {
                perfil = "Administrador";
            }
            else if (atribuirAdmin &&
                     User.Identity != null &&
                     User.Identity.IsAuthenticated &&
                     User.IsInRole("Administrador"))
            {
                perfil = "Administrador";
            }

            var usuario = new Usuario
            {
                Nome = nome,
                Email = email,
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(senha),
                Perfil = perfil,
                Ativo = true
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Cadastro realizado com sucesso. Faça o login.";
            return RedirectToAction("Login");
        }

        // =========================
        // ACESSO NEGADO
        // =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AcessoNegado()
        {
            return View();
        }
    }
}