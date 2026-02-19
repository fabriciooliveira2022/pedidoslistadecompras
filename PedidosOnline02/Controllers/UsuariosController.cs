using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;
using PedidosOnline02.Models;
using PedidosOnline02.Security;
using System.Collections.Generic;
using System.Linq;

namespace PedidosOnline02.Controllers
{
    [Authorize] // 🔹 Exige login
    public class UsuariosController : Controller
    {
        private readonly AppDbContext _context;

        public UsuariosController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // LISTAGEM
        // =========================
        [Permissao("usuarios", "Visualizar")]
        public IActionResult Index(string nome, string status)
        {
            var usuarios = _context.Usuarios
                .AsNoTracking()
                .Where(u =>
                    u.Perfil != "ADMIN_SUPORTE" &&
                    u.Email != "contato@pedidoslistadecompras.com.br"
                )
                .AsQueryable();

            // 🔍 Filtro por nome
            if (!string.IsNullOrWhiteSpace(nome))
            {
                usuarios = usuarios.Where(u =>
                    EF.Functions.ILike(u.Nome, $"%{nome}%")
                );
            }

            // 🟢⚪ Filtro por status
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Ativo")
                    usuarios = usuarios.Where(u => u.Ativo);

                if (status == "Inativo")
                    usuarios = usuarios.Where(u => !u.Ativo);
            }

            return View(
                usuarios
                    .OrderBy(u => u.Nome)
                    .ToList()
            );
        }

        // =========================
        // CREATE
        // =========================
        [Permissao("usuarios", "Inserir")]
        public IActionResult Create()
        {
            ViewBag.Perfis = GetPerfis();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("usuarios", "Inserir")]
        public IActionResult Create(Usuario usuario, string senha)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(senha))
            {
                ModelState.AddModelError("", "Preencha todos os campos.");
                ViewBag.Perfis = GetPerfis();
                return View(usuario);
            }

            if (_context.Usuarios.Any(u => u.Email == usuario.Email))
            {
                ModelState.AddModelError("", "E-mail já cadastrado.");
                ViewBag.Perfis = GetPerfis();
                return View(usuario);
            }

            usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(senha);
            usuario.Ativo = true;

            // Primeiro usuário vira Administrador automaticamente
            if (!_context.Usuarios.Any())
                usuario.Perfil = "Administrador";

            _context.Usuarios.Add(usuario);
            _context.SaveChanges();

            TempData["Sucesso"] = "Cadastro de usuário realizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDITAR USUÁRIO
        // =========================
        [Permissao("usuarios", "Editar")]
        public IActionResult Edit(int id)
        {
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null)
                return NotFound();

            ViewBag.Perfis = GetPerfis();
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("usuarios", "Editar")]
        public IActionResult Edit(int id, string nome, string email, string perfil, bool ativo)
        {
            if (string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("", "Nome e Email são obrigatórios.");
                var usuario = _context.Usuarios.Find(id);
                ViewBag.Perfis = GetPerfis();
                return View(usuario);
            }

            var usuarioDb = _context.Usuarios.Find(id);
            if (usuarioDb == null)
                return NotFound();

            usuarioDb.Nome = nome;
            usuarioDb.Email = email;
            usuarioDb.Perfil = perfil;
            usuarioDb.Ativo = ativo;

            _context.SaveChanges();

            TempData["Sucesso"] = "Dados atualizados com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE USUÁRIO
        // =========================
        [Permissao("usuarios", "Excluir")]
        public IActionResult Delete(int id)
        {
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null)
                return NotFound();

            return View(usuario);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Permissao("usuarios", "Excluir")]
        public IActionResult DeleteConfirmed(int id)
        {
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null)
                return NotFound();

            _context.Usuarios.Remove(usuario);
            _context.SaveChanges();

            TempData["Sucesso"] = "Usuário excluído com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // ALTERAR MINHA SENHA (GET)
        // =========================
        [Authorize]
        public IActionResult MinhaSenha()
        {
            return View();
        }

        // =========================
        // ALTERAR MINHA SENHA (POST)
        // =========================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult MinhaSenha(string novaSenha, string confirmarSenha)
        {
            if (string.IsNullOrWhiteSpace(novaSenha))
            {
                ModelState.AddModelError("", "Informe a nova senha.");
                return View();
            }

            if (novaSenha != confirmarSenha)
            {
                ModelState.AddModelError("", "As senhas não coincidem.");
                return View();
            }

            var userId = int.Parse(
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value
            );

            var usuario = _context.Usuarios.Find(userId);
            if (usuario == null)
                return Unauthorized();

            // 🔐 BCrypt padrão (compatível PostgreSQL)
            usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(novaSenha);
            _context.SaveChanges();

            TempData["Sucesso"] = "Senha alterada com sucesso!";
            return RedirectToAction("Index", "Dashboard");
        }

        // =========================
        // PERMISSÕES (GET)
        // =========================
        [Permissao("usuarios", "Editar")]
        public IActionResult Permissoes(int id)
        {
            var usuario = _context.Usuarios.Find(id);
            if (usuario == null)
                return NotFound();

            var telas = new[] { "dashboard", "clientes", "produtos", "pedidos", "usuarios" };

            var permissoes = _context.Permissoes
                .Where(p => p.UsuarioId == id)
                .ToList();

            // 🔹 Cria permissões automaticamente se não existir
            foreach (var tela in telas)
            {
                if (!permissoes.Any(p => p.Tela == tela))
                {
                    var nova = new Permissao
                    {
                        UsuarioId = id,
                        Tela = tela,
                        PodeVisualizar = tela == "Dashboard",
                        PodeInserir = false,
                        PodeEditar = false,
                        PodeExcluir = false
                    };
                    _context.Permissoes.Add(nova);
                    permissoes.Add(nova);
                }
            }

            _context.SaveChanges();

            ViewBag.Usuario = usuario;
            return View(permissoes.OrderBy(p => p.Tela).ToList());
        }

        // =========================
        // PERMISSÕES (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("usuarios", "Editar")]
        public IActionResult Permissoes(List<Permissao> permissoes)
        {
            foreach (var p in permissoes)
            {
                var db = _context.Permissoes.Find(p.Id);
                if (db == null) continue;

                db.PodeVisualizar = p.PodeVisualizar;
                db.PodeInserir = p.PodeInserir;
                db.PodeEditar = p.PodeEditar;
                db.PodeExcluir = p.PodeExcluir;
            }

            _context.SaveChanges();

            TempData["Sucesso"] = "Permissões atualizadas com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // AUXILIAR - LISTA DE PERFIS
        // =========================
        private List<SelectListItem> GetPerfis()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Value = "Administrador", Text = "Administrador" },
                new SelectListItem { Value = "Gerente", Text = "Gerente" },
                new SelectListItem { Value = "Usuario", Text = "Usuário" }
            };
        }
    }
}