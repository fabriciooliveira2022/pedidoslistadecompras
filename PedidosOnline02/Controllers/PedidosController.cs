using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;
using PedidosOnline02.Models;
using PedidosOnline02.Security;
using System.Text;

namespace PedidosOnline02.Controllers
{
    [Authorize] // 🔹 Apenas login
    public class PedidosController : Controller
    {
        private readonly AppDbContext _context;

        public PedidosController(AppDbContext context)
        {
            _context = context;
        }

        // ===============================
        // FORMAS DE PAGAMENTO
        // ===============================
        private List<string> GetFormasPagamento() => new()
        {
            "Dinheiro",
            "Cartão",
            "Pix",
        };

        // ===============================
        // INDEX
        // ===============================

        [Permissao("pedidos", "Visualizar")]
        public IActionResult Index(
            int? clienteId,
            string formaPagamento,
            DateTime? dataInicio,
            DateTime? dataFim,
            bool hoje = false,
            string sort = "data",
            string dir = "desc",
            int page = 1)
        {
            int pageSize = 20;

            var query = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .AsQueryable();

            if (clienteId.HasValue)
                query = query.Where(p => p.ClienteId == clienteId);

            if (!string.IsNullOrEmpty(formaPagamento))
                query = query.Where(p => p.FormaPagamento == formaPagamento);

            if (hoje)
            {
                // Começo e fim do dia no horário local do usuário
                var hojeLocal = DateTime.Today;
                var inicioDiaUtc = hojeLocal.ToUniversalTime(); // 00:00 local convertido para UTC
                var fimDiaUtc = hojeLocal.AddDays(1).ToUniversalTime(); // 00:00 do dia seguinte UTC

                query = query.Where(p => p.Data >= inicioDiaUtc && p.Data < fimDiaUtc);
            }
            else
            {
                if (dataInicio.HasValue)
                    query = query.Where(p => p.Data >= dataInicio.Value.ToUniversalTime());

                if (dataFim.HasValue)
                    query = query.Where(p => p.Data < dataFim.Value.AddDays(1).ToUniversalTime());
            }

            query = sort switch
            {
                "cliente" => dir == "asc"
                    ? query.OrderBy(p => p.Cliente.Nome)
                    : query.OrderByDescending(p => p.Cliente.Nome),

                "total" => dir == "asc"
                    ? query.OrderBy(p => p.Itens.Sum(i => i.Quantidade * i.PrecoUnitario))
                    : query.OrderByDescending(p => p.Itens.Sum(i => i.Quantidade * i.PrecoUnitario)),

                _ => dir == "asc"
                    ? query.OrderBy(p => p.Data)
                    : query.OrderByDescending(p => p.Data)
            };

            var totalRegistros = query.Count();

            var pedidos = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.TotalPagina = pedidos.Sum(p => p.TotalCalculado);
            ViewBag.Clientes = _context.Clientes.ToList();
            ViewBag.FormasPagamento = GetFormasPagamento();
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalRegistros / (double)pageSize);

            return View(pedidos);
        }

        // ===============================
        // CREATE
        // ===============================
        [Permissao("pedidos", "Inserir")]
        public IActionResult Create()
        {
            ViewBag.Clientes = _context.Clientes.ToList();
            ViewBag.Produtos = _context.Produtos.ToList();
            ViewBag.FormasPagamento = GetFormasPagamento();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("pedidos", "Inserir")]
        public IActionResult Create(
            int ClienteId,
            string FormaPagamento,
            int[] ProdutoId,
            int[] Quantidade)
        {
            if (ProdutoId == null || Quantidade == null || ProdutoId.Length != Quantidade.Length)
            {
                TempData["Erro"] = "Itens do pedido inválidos.";
                return RedirectToAction(nameof(Create));
            }

            var pedido = new Pedido
            {
                ClienteId = ClienteId,
                FormaPagamento = FormaPagamento,
                Data = DateTime.UtcNow,
                Itens = new List<PedidoItem>()
            };

            for (int i = 0; i < ProdutoId.Length; i++)
            {
                var produto = _context.Produtos.Find(ProdutoId[i]);
                if (produto == null) continue;

                pedido.Itens.Add(new PedidoItem
                {
                    ProdutoId = produto.Id,
                    Quantidade = Quantidade[i],
                    PrecoUnitario = produto.Preco
                });
            }

            pedido.Total = pedido.TotalCalculado;

            _context.Pedidos.Add(pedido);
            _context.SaveChanges();

            TempData["Sucesso"] = "Pedido criado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // EDIT (GET)
        // ===============================
        [HttpGet]
        [Permissao("pedidos", "Editar")]
        public IActionResult Edit(int id)
        {
            var pedido = _context.Pedidos
                .Include(p => p.Itens)
                .FirstOrDefault(p => p.Id == id);

            if (pedido == null)
                return NotFound();

            ViewBag.Clientes = _context.Clientes.ToList();
            ViewBag.Produtos = _context.Produtos.ToList();
            ViewBag.FormasPagamento = GetFormasPagamento();

            return View(pedido);
        }

        // ===============================
        // COPIAR PEDIDOS
        // ===============================
        [Permissao("pedidos", "Inserir")]
        public IActionResult Copiar(int id)
        {
            // 🔹 Recupera pedido original com itens
            var pedidoOriginal = _context.Pedidos
                .Include(p => p.Itens)
                .FirstOrDefault(p => p.Id == id);

            if (pedidoOriginal == null)
            {
                TempData["Erro"] = "Pedido não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            // 🔹 Cria novo pedido
            var novoPedido = new Pedido
            {
                ClienteId = pedidoOriginal.ClienteId,
                FormaPagamento = pedidoOriginal.FormaPagamento,
                Data = DateTime.UtcNow,
                Itens = new List<PedidoItem>()
            };

            // 🔹 Copia os itens
            foreach (var item in pedidoOriginal.Itens)
            {
                novoPedido.Itens.Add(new PedidoItem
                {
                    ProdutoId = item.ProdutoId,
                    Quantidade = item.Quantidade,
                    PrecoUnitario = item.PrecoUnitario
                });
            }

            // 🔹 Calcula total
            novoPedido.Total = novoPedido.Itens.Sum(i => i.Quantidade * i.PrecoUnitario);

            // 🔹 Salva novo pedido no banco
            _context.Pedidos.Add(novoPedido);
            _context.SaveChanges();

            TempData["Sucesso"] = "Pedido copiado com sucesso!";

            // 🔹 Redireciona para edição do novo pedido
            return RedirectToAction("Edit", new { id = novoPedido.Id });
        }

        // ===============================
        // EDIT (POST)
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permissao("pedidos", "Editar")]
        public IActionResult Edit(Pedido model)
        {
            // 🔹 Validação manual do pedido
            if (model.ClienteId <= 0 || string.IsNullOrWhiteSpace(model.FormaPagamento))
            {
                TempData["Erro"] = "Cliente e forma de pagamento são obrigatórios.";
                ViewBag.Clientes = _context.Clientes.ToList();
                ViewBag.Produtos = _context.Produtos.ToList();
                ViewBag.FormasPagamento = GetFormasPagamento();
                return View(model);
            }

            // 🔹 Filtra apenas itens válidos
            var itensForm = model.Itens?.Where(i => i.ProdutoId > 0 && i.Quantidade > 0).ToList() ?? new List<PedidoItem>();
            if (!itensForm.Any())
            {
                TempData["Erro"] = "Adicione ao menos um item válido ao pedido.";
                ViewBag.Clientes = _context.Clientes.ToList();
                ViewBag.Produtos = _context.Produtos.ToList();
                ViewBag.FormasPagamento = GetFormasPagamento();
                return View(model);
            }

            // 🔹 Recupera pedido do banco
            var pedido = _context.Pedidos
                .Include(p => p.Itens)
                .FirstOrDefault(p => p.Id == model.Id);

            if (pedido == null)
                return NotFound();

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                // Atualiza dados principais
                pedido.ClienteId = model.ClienteId;
                pedido.FormaPagamento = model.FormaPagamento;

                _context.SaveChanges(); // garante que pedido.Id esteja definido

                // =========================
                // REMOVER ITENS EXCLUÍDOS
                // =========================
                var idsForm = itensForm.Where(i => i.Id > 0).Select(i => i.Id).ToList();
                var itensRemover = pedido.Itens.Where(i => !idsForm.Contains(i.Id)).ToList();
                if (itensRemover.Any())
                    _context.PedidoItens.RemoveRange(itensRemover);

                // =========================
                // ATUALIZAR OU ADICIONAR ITENS
                // =========================
                foreach (var item in itensForm)
                {
                    var precoProduto = _context.Produtos
                        .Where(p => p.Id == item.ProdutoId)
                        .Select(p => p.Preco)
                        .FirstOrDefault();

                    if (item.Id > 0)
                    {
                        // Atualiza item existente
                        var itemDb = pedido.Itens.First(i => i.Id == item.Id);
                        itemDb.ProdutoId = item.ProdutoId;
                        itemDb.Quantidade = item.Quantidade;
                        itemDb.PrecoUnitario = precoProduto;
                    }
                    else
                    {
                        // Adiciona novo item
                        _context.PedidoItens.Add(new PedidoItem
                        {
                            PedidoId = pedido.Id,
                            ProdutoId = item.ProdutoId,
                            Quantidade = item.Quantidade,
                            PrecoUnitario = precoProduto
                        });
                    }
                }

                // =========================
                // RECALCULAR TOTAL DO PEDIDO
                // =========================
                pedido.Total = _context.PedidoItens
                    .Where(i => i.PedidoId == pedido.Id)
                    .Sum(i => i.Quantidade * i.PrecoUnitario);

                _context.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }

            TempData["Sucesso"] = "Pedido atualizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // DELETE
        // ===============================
        [Permissao("pedidos", "Excluir")]
        public IActionResult Delete(int id)
        {
            var pedido = _context.Pedidos
                .Include(p => p.Cliente)
                .FirstOrDefault(p => p.Id == id);

            if (pedido == null) return NotFound();

            return View(pedido);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Permissao("pedidos", "Excluir")]
        public IActionResult DeleteConfirmed(int id)
        {
            var pedido = _context.Pedidos
                .Include(p => p.Itens)
                .FirstOrDefault(p => p.Id == id);

            if (pedido == null) return NotFound();

            _context.PedidoItens.RemoveRange(pedido.Itens);
            _context.Pedidos.Remove(pedido);
            _context.SaveChanges();

            TempData["Sucesso"] = "Pedido removido com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // RECIBO
        // ===============================
        [Permissao("pedidos", "Visualizar")]
        public IActionResult Recibo(int id)
        {
            var pedido = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .FirstOrDefault(p => p.Id == id);

            if (pedido == null) return NotFound();
            return View(pedido);
        }

        // ===============================
        // EXPORTAR CSV
        // ===============================
        [Permissao("pedidos", "Visualizar")]
        public IActionResult ExportarCsv(
            int? clienteId,
            string formaPagamento,
            DateTime? dataInicio,
            DateTime? dataFim
        )
        {
            var pedidos = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .AsQueryable();

            if (clienteId.HasValue)
                pedidos = pedidos.Where(p => p.ClienteId == clienteId);

            if (!string.IsNullOrEmpty(formaPagamento))
                pedidos = pedidos.Where(p => p.FormaPagamento == formaPagamento);

            if (dataInicio.HasValue)
                pedidos = pedidos.Where(p => p.Data >= dataInicio.Value);

            if (dataFim.HasValue)
                pedidos = pedidos.Where(p => p.Data < dataFim.Value.AddDays(1));

            var sb = new StringBuilder();
            sb.AppendLine("Id;Data;Cliente;Produtos;FormaPagamento;Total");

            foreach (var p in pedidos)
            {
                var produtos = string.Join(" | ",
                    p.Itens.Select(i => $"{i.Produto.Nome} ({i.Quantidade})"));

                sb.AppendLine($"{p.Id};{p.Data:dd/MM/yyyy};{p.Cliente.Nome};{produtos};{p.FormaPagamento};{p.Total:N2}");
            }

            var bytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                .ToArray();

            return File(bytes, "text/csv; charset=utf-8", "pedidos.csv");
        }

        // ===============================
        // RELATÓRIO RESUMIDO
        // ===============================
        [Permissao("pedidos", "Visualizar")]
        public IActionResult RelatorioResumido(
    int? clienteId,
    string formaPagamento,
    DateTime dataInicio,
    DateTime dataFim)
        {
            // Converte para UTC para compatibilidade com PostgreSQL
            var inicioUtc = dataInicio.Date.ToUniversalTime();
            var fimUtc = dataFim.Date.AddDays(1).ToUniversalTime();

            // Consulta base
            var query = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .Where(p => p.Data >= inicioUtc && p.Data < fimUtc)
                .AsQueryable();

            // Filtro opcional por cliente
            if (clienteId.HasValue)
                query = query.Where(p => p.ClienteId == clienteId.Value);

            // Filtro opcional por forma de pagamento
            if (!string.IsNullOrWhiteSpace(formaPagamento))
                query = query.Where(p => p.FormaPagamento == formaPagamento);

            // Ordena por data
            var pedidos = query.OrderBy(p => p.Data).ToList();

            ViewBag.TotalGeral = pedidos.Sum(p => p.Total);
            ViewBag.Periodo = $"Pedidos de {dataInicio:dd/MM/yyyy} até {dataFim:dd/MM/yyyy}";
            ViewBag.ClienteId = clienteId;
            ViewBag.FormaPagamento = formaPagamento;
            ViewBag.Clientes = _context.Clientes.ToList();
            ViewBag.FormasPagamento = GetFormasPagamento();

            return View(pedidos);
        }

        // ===============================
        // RELATÓRIO COMPLETO
        // ===============================

        [Permissao("pedidos", "Visualizar")]
        public IActionResult Relatorio(int? clienteId, string formaPagamento, DateTime? dataInicio, DateTime? dataFim)
        {
            var pedidos = _context.Pedidos
                .Include(p => p.Cliente)
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .AsQueryable();

            if (clienteId.HasValue)
                pedidos = pedidos.Where(p => p.ClienteId == clienteId);

            if (!string.IsNullOrEmpty(formaPagamento))
                pedidos = pedidos.Where(p => p.FormaPagamento == formaPagamento);

            if (dataInicio.HasValue)
                pedidos = pedidos.Where(p => p.Data >= dataInicio.Value.Date.ToUniversalTime());

            if (dataFim.HasValue)
                pedidos = pedidos.Where(p => p.Data < dataFim.Value.Date.AddDays(1).ToUniversalTime());

            var resultado = pedidos.Select(p => new
            {
                p.Id,
                p.Data,
                ClienteNome = p.Cliente.Nome,
                p.FormaPagamento,
                Itens = p.Itens.Select(i => new
                {
                    Produto = i.Produto.Nome,
                    i.Quantidade,
                    i.PrecoUnitario,
                    TotalItem = i.Quantidade * i.PrecoUnitario
                }).ToList(),
                Total = p.Itens.Sum(i => i.Quantidade * i.PrecoUnitario)
            }).ToList();

            return View(resultado);
        }
    }
}