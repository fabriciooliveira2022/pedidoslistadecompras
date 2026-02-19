using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PedidosOnline02.Data;

namespace PedidosOnline02.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string mes)
        {
            // =========================
            // 🔹 PERÍODO (SEMPRE UTC)
            // =========================
            DateTime inicioUtc;
            DateTime fimUtc;

            if (!string.IsNullOrEmpty(mes))
            {
                var dataBase = DateTime.ParseExact(
                    mes + "-01",
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture
                );

                inicioUtc = DateTime.SpecifyKind(dataBase, DateTimeKind.Utc);
            }
            else
            {
                var agoraUtc = DateTime.UtcNow;

                inicioUtc = new DateTime(
                    agoraUtc.Year,
                    agoraUtc.Month,
                    1,
                    0, 0, 0,
                    DateTimeKind.Utc
                );

                mes = inicioUtc.ToString("yyyy-MM");
            }

            fimUtc = inicioUtc.AddMonths(1);

            ViewBag.MesSelecionado = mes;

            // =========================
            // 🔹 TOTAIS GERAIS
            // =========================
            ViewBag.TotalPedidosGeral = await _context.Pedidos.CountAsync();
            ViewBag.TotalProdutosGeral = await _context.Produtos.CountAsync();
            ViewBag.TotalClientesGeral = await _context.Clientes.CountAsync();

            // =========================
            // 🔹 PEDIDOS DO MÊS (UTC + CLIENTE VÁLIDO)
            // =========================
            var pedidosMes = await _context.Pedidos
                .Include(p => p.Cliente) // ✅ navegação
                .Include(p => p.Itens)
                    .ThenInclude(i => i.Produto)
                .Where(p =>
                    p.ClienteId > 0 &&        // ✅ filtro
                    p.Data >= inicioUtc &&
                    p.Data < fimUtc
                )
                .ToListAsync();

            // =========================
            // 🔹 FATURAMENTO
            // =========================
            ViewBag.FaturamentoTotal = await _context.PedidoItens
                .SumAsync(i => i.Quantidade * i.PrecoUnitario);

            ViewBag.FaturamentoMes = pedidosMes.Sum(p => p.Total);

            // =========================
            // 🔹 TOTAL DE PEDIDOS DO MÊS
            // =========================
            ViewBag.TotalPedidosMes = pedidosMes.Count;

            // =========================
            // 🔹 COMPRA MAIS BARATA DO MÊS
            // =========================
            ViewBag.CompraMaisBarataMes = pedidosMes
                .OrderBy(p => p.Total)
                .Select(p => new
                {
                    Valor = p.Total,
                    Data = p.Data.ToLocalTime()
                })
                .FirstOrDefault();

            // =========================
            // 🔹 TOP 3 CLIENTES DO MÊS
            // =========================
            ViewBag.Top3ClientesMes = pedidosMes
                .GroupBy(p => p.Cliente.Nome)
                .Select(g => new
                {
                    Nome = g.Key,
                    Compras = g.Count(),
                    Valor = g.Sum(x => x.Total)
                })
                .OrderByDescending(x => x.Valor)
                .Take(3)
                .ToList();

            // =========================
            // 🔹 PRODUTOS MAIS VENDIDOS
            // =========================
            ViewBag.ProdutosMaisVendidosMes = pedidosMes
                .SelectMany(p => p.Itens)
                .GroupBy(i => i.Produto.Nome)
                .Select(g => new
                {
                    Nome = g.Key,
                    Quantidade = g.Sum(x => x.Quantidade)
                })
                .OrderByDescending(x => x.Quantidade)
                .Take(5)
                .ToList();

            // =========================
            // 🔹 FORMAS DE PAGAMENTO
            // =========================
            ViewBag.FormasPagamentoMes = pedidosMes
                .GroupBy(p => p.FormaPagamento)
                .Select(g => new
                {
                    Forma = g.Key,
                    Total = g.Sum(x => x.Total)
                })
                .ToList();

            return View();
        }
    }
}