using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PedidosOnline02.Data;
using PedidosOnline02.Models;
using PedidosOnline02.Security;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace PedidosOnline02.Controllers
{
    public class ClientesController : Controller
    {
        private readonly AppDbContext _context;

        public ClientesController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // LISTAR
        // =========================
        [Permissao("clientes", "Visualizar")]
        public IActionResult Index(string busca, string sort = "nome", string dir = "asc")
        {
            var query = _context.Clientes.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(c => c.Nome.ToLower().Contains(busca.ToLower()));

            query = sort switch
            {
                "nome" => dir == "desc"
                    ? query.OrderByDescending(c => c.Nome)
                    : query.OrderBy(c => c.Nome),
                _ => query.OrderBy(c => c.Nome)
            };

            return View(query.ToList());
        }

        // =========================
        // CRIAR
        // =========================
        [Permissao("clientes", "Inserir")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("clientes", "Inserir")]
        public IActionResult Create(Cliente cliente)
        {
            if (!ModelState.IsValid)
                return View(cliente);

            cliente.Cpf = NormalizarCpf(cliente.Cpf);

            _context.Clientes.Add(cliente);
            _context.SaveChanges();

            TempData["Sucesso"] = "Cliente cadastrado com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDITAR
        // =========================
        [Permissao("clientes", "Editar")]
        public IActionResult Edit(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();

            return View(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("clientes", "Editar")]
        public IActionResult Edit(Cliente cliente)
        {
            if (!ModelState.IsValid)
                return View(cliente);

            cliente.Cpf = NormalizarCpf(cliente.Cpf);

            _context.Clientes.Update(cliente);
            _context.SaveChanges();

            TempData["Sucesso"] = "Cliente atualizado com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EXCLUIR
        // =========================
        [Permissao("clientes", "Excluir")]
        public IActionResult Delete(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();

            return View(cliente);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Permissao("clientes", "Excluir")]
        public IActionResult DeleteConfirmed(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();

            _context.Clientes.Remove(cliente);
            _context.SaveChanges();

            TempData["Sucesso"] = "Cliente removido com sucesso!";
            return RedirectToAction(nameof(Index));
        }

        // =========================
        // IMPORTAR CSV (;)
        // =========================
        [Permissao("clientes", "Inserir")]
        public IActionResult Importar()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("clientes", "Inserir")]
        public IActionResult Importar(IFormFile arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
            {
                TempData["Erro"] = "Arquivo não informado.";
                return RedirectToAction(nameof(Index));
            }

            int inseridos = 0;
            int atualizados = 0;
            int erros = 0;

            using var reader = new StreamReader(arquivo.OpenReadStream(), Encoding.UTF8);
            var linhas = reader.ReadToEnd()
                               .Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (var linha in linhas.Skip(1)) // pula cabeçalho
            {
                try
                {
                    var col = linha.Trim().Split(';');

                    // Compatível com CSV antigo (sem CPF)
                    if (col.Length < 8)
                        throw new Exception("Formato inválido");

                    var email = col[7].Trim();
                    if (string.IsNullOrWhiteSpace(email))
                        throw new Exception("Email vazio");

                    var cliente = _context.Clientes.FirstOrDefault(c => c.Email == email);

                    if (cliente == null)
                    {
                        cliente = new Cliente();
                        _context.Clientes.Add(cliente);
                        inseridos++;
                    }
                    else
                    {
                        atualizados++;
                    }

                    cliente.Nome = col[0].Trim();
                    cliente.Sexo = col[1].Trim();

                    cliente.DataNascimento = DateTime.ParseExact(
                        col[2].Trim(),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture
                    );

                    cliente.Endereco = col[3].Trim();
                    cliente.Cidade = col[4].Trim();
                    cliente.Estado = col[5].Trim();
                    cliente.Telefone = col[6].Trim();
                    cliente.Email = email;

                    // 🔹 CPF (posição 8 se existir)
                    if (col.Length >= 9)
                        cliente.Cpf = NormalizarCpf(col[8].Trim());
                }
                catch
                {
                    erros++;
                }
            }

            _context.SaveChanges();

            TempData["Sucesso"] =
                $"Importação concluída | Inseridos: {inseridos} | Atualizados: {atualizados} | Erros: {erros}";

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // UTIL
        // =========================
        private string? NormalizarCpf(string? cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf))
                return null;

            // remove tudo que não for número
            var somenteNumeros = new string(cpf.Where(char.IsDigit).ToArray());

            return somenteNumeros.Length == 11 ? somenteNumeros : null;
        }
    }
}