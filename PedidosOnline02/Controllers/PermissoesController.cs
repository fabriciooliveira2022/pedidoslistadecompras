using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PedidosOnline02.Data;
using PedidosOnline02.Models;

namespace PedidosOnline02.Controllers
{
    [Authorize] // 🔹 ESSENCIAL
    public class PermissoesController : Controller
    {
        private readonly AppDbContext _context;

        public PermissoesController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // EDITAR PERMISSÕES
        // =========================
        [Permissao("Permissoes", "Editar")]
        public IActionResult Editar(int usuarioId)
        {
            ViewBag.Usuario = _context.Usuarios.Find(usuarioId);

            return View(
                _context.Permissoes
                    .Where(p => p.UsuarioId == usuarioId)
                    .ToList()
            );
        }

        // =========================
        // SALVAR
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("Permissoes", "Editar")]
        public IActionResult Salvar(List<Permissao> permissoes)
        {
            foreach (var p in permissoes)
            {
                _context.Update(p);
            }

            _context.SaveChanges();
            return RedirectToAction("Index", "Usuarios");
        }
    }
}