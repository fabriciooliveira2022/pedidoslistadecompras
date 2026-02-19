using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;
using PedidosOnline02.Models;
using PedidosOnline02.Security;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PedidosOnline02.Controllers
{
    [Authorize]
    public class ProdutosController : Controller
    {
        private readonly AppDbContext _context;

        public ProdutosController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // LISTAR
        // =========================
        [Permissao("produtos", "Visualizar")]
        public IActionResult Index(string busca)
        {
            var query = _context.Produtos.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(p => p.Nome.ToLower().Contains(busca.ToLower()));

            return View(query.OrderBy(p => p.Nome).ToList());
        }

        // =========================
        // IMPORTAR CSV (GET)
        // =========================
        [Permissao("produtos", "Inserir")]
        public IActionResult Importar()
        {
            return View();
        }

        // =========================
        // IMPORTAR CSV (POST)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("produtos", "Inserir")]
        public IActionResult Importar(IFormFile arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
            {
                TempData["Erro"] = "Selecione um arquivo CSV.";
                return RedirectToAction(nameof(Importar));
            }

            int inseridos = 0;
            int atualizados = 0;

            using var reader = new StreamReader(arquivo.OpenReadStream());
            reader.ReadLine(); // pula cabeçalho

            while (!reader.EndOfStream)
            {
                var linha = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(linha)) continue;

                var dados = linha.Split(';');
                if (dados.Length < 2) continue;

                var nome = dados[0].Trim();
                if (!decimal.TryParse(
                        dados[1].Replace(",", "."),
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out decimal preco))
                    continue;

                var produto = _context.Produtos
                    .FirstOrDefault(p => p.Nome.ToLower() == nome.ToLower());

                if (produto == null)
                {
                    _context.Produtos.Add(new Produto
                    {
                        Nome = nome,
                        Preco = preco
                    });
                    inseridos++;
                }
                else
                {
                    produto.Preco = preco;
                    atualizados++;
                }
            }

            _context.SaveChanges();

            TempData["Sucesso"] =
                $"Importação concluída: {inseridos} inseridos, {atualizados} atualizados.";

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // CRUD NORMAL
        // =========================
        [Permissao("produtos", "Inserir")]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("produtos", "Inserir")]
        public IActionResult Create(Produto produto)
        {
            if (!ModelState.IsValid) return View(produto);

            _context.Produtos.Add(produto);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        [Permissao("produtos", "Editar")]
        public IActionResult Edit(int id)
        {
            var produto = _context.Produtos.Find(id);
            if (produto == null) return RedirectToAction(nameof(Index));

            return View(produto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("produtos", "Editar")]
        public IActionResult Edit(Produto produto)
        {
            if (!ModelState.IsValid) return View(produto);

            _context.Produtos.Update(produto);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index));
        }

        [Permissao("produtos", "Excluir")]
        public IActionResult Delete(int id)
        {
            var produto = _context.Produtos.Find(id);
            if (produto == null) return RedirectToAction(nameof(Index));

            return View(produto);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Permissao("produtos", "Excluir")]
        public IActionResult DeleteConfirmed(int id)
        {
            var produto = _context.Produtos.Find(id);
            if (produto != null)
            {
                _context.Produtos.Remove(produto);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}