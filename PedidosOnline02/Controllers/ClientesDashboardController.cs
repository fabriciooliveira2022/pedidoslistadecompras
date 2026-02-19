using Microsoft.AspNetCore.Mvc;
using PedidosOnline02.Data;
using System;
using System.Linq;
using System.Text;

namespace PedidosOnline02.Controllers
{
    public class ClientesDashboardController : Controller
    {
        private readonly AppDbContext _context;

        public ClientesDashboardController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(int? mes)
        {
            // 🔹 Usa data UTC apenas para referência
            var hoje = DateTime.UtcNow.Date;

            // 🔹 Trazer dados para memória (evita erro PostgreSQL + DateTime)
            var clientes = _context.Clientes
                .Select(c => new
                {
                    c.Nome,
                    c.Sexo,
                    c.Cidade,
                    c.Estado,
                    c.DataNascimento,
                    c.Telefone,
                    c.Email
                })
                .ToList();

            // 🎂 Filtro de aniversariantes
            if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12)
            {
                clientes = clientes
                    .Where(c => c.DataNascimento.Month == mes.Value)
                    .ToList();
            }

            // 🔢 Quantidade
            ViewBag.TotalClientes = clientes.Count;

            // 👤 Sexo
            ViewBag.PorSexo = clientes
                .GroupBy(c => c.Sexo)
                .Select(g => new { Sexo = g.Key, Total = g.Count() })
                .ToList();

            // 🏙️ Cidade
            ViewBag.PorCidade = clientes
                .GroupBy(c => c.Cidade)
                .Select(g => new { Cidade = g.Key, Total = g.Count() })
                .OrderByDescending(x => x.Total)
                .Take(10)
                .ToList();

            // 🗺️ Estado
            ViewBag.PorEstado = clientes
                .GroupBy(c => c.Estado)
                .Select(g => new { Estado = g.Key, Total = g.Count() })
                .ToList();

            // 🎯 Faixa etária (100% em memória)
            ViewBag.FaixaEtaria = clientes
                .Select(c =>
                {
                    var idade = hoje.Year - c.DataNascimento.Year;
                    if (c.DataNascimento.Date > hoje.AddYears(-idade))
                        idade--;

                    return idade;
                })
                .GroupBy(idade =>
                    idade <= 18 ? "Até 18" :
                    idade <= 30 ? "19 a 30" :
                    idade <= 45 ? "31 a 45" :
                    idade <= 60 ? "46 a 60" :
                    "60+")
                .Select(g => new { Faixa = g.Key, Total = g.Count() })
                .ToList();

            // 🎂 Lista de aniversariantes
            ViewBag.Aniversariantes = clientes
                .OrderBy(c => c.DataNascimento.Month)
                .ThenBy(c => c.DataNascimento.Day)
                .Select(c =>
                {
                    var idade = hoje.Year - c.DataNascimento.Year;
                    if (c.DataNascimento.Date > hoje.AddYears(-idade))
                        idade--;

                    return new
                    {
                        c.Nome,
                        c.DataNascimento,
                        c.Cidade,
                        c.Estado,
                        Idade = idade,
                        c.Telefone,
                        c.Email
                    };
                })
                .ToList();

            return View();
        }

        // =========================
        // EXPORTAR CSV
        // =========================
        public IActionResult ExportarAniversariantesCsv(int? mes)
        {
            var hoje = DateTime.UtcNow.Date;

            var clientes = _context.Clientes
                .Select(c => new
                {
                    c.Nome,
                    c.DataNascimento,
                    c.Cidade,
                    c.Estado,
                    c.Telefone,
                    c.Email
                })
                .ToList();

            if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12)
            {
                clientes = clientes
                    .Where(c => c.DataNascimento.Month == mes.Value)
                    .ToList();
            }

            var sb = new StringBuilder();
            sb.AppendLine("Nome;DataNascimento;Cidade;Estado;Idade;Telefone;Email");

            foreach (var c in clientes.OrderBy(c => c.DataNascimento.Month).ThenBy(c => c.DataNascimento.Day))
            {
                var idade = hoje.Year - c.DataNascimento.Year;
                if (c.DataNascimento.Date > hoje.AddYears(-idade))
                    idade--;

                sb.AppendLine(
                    $"{c.Nome};{c.DataNascimento:dd/MM/yyyy};{c.Cidade};{c.Estado};{idade};{c.Telefone};{c.Email}"
                );
            }

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                mes.HasValue ? $"aniversariantes_mes_{mes}.csv" : "aniversariantes.csv"
            );
        }
    }
}