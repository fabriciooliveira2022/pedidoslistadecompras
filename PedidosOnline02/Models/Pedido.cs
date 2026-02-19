using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace PedidosOnline02.Models
{
    [Table("pedidos")] // tabela exatamente como no banco
    public class Pedido
    {
        // =========================
        // 🔹 CHAVE PRIMÁRIA
        // =========================
        [Key]
        [Column("id")]
        public int Id { get; set; }

        // =========================
        // 🔹 DATA (SEMPRE UTC)
        // =========================
        [Column("data")]
        public DateTime Data { get; set; } = DateTime.UtcNow;

        // =========================
        // 🔹 FK CLIENTE
        // =========================
        [Column("clienteid")]
        public int ClienteId { get; set; }

        [ForeignKey("ClienteId")]
        public Cliente Cliente { get; set; } = null!;

        // =========================
        // 🔹 TOTAL (BANCO)
        // =========================
        [Column("total")]
        public decimal Total { get; set; }

        // =========================
        // 🔹 FORMA DE PAGAMENTO
        // =========================
        [Column("formapagamento")]
        [Required]
        public string FormaPagamento { get; set; } = string.Empty;

        // =========================
        // 🔹 ITENS
        // =========================
        public List<PedidoItem> Itens { get; set; } = new();

        // =========================
        // 🔹 TOTAL CALCULADO (MEMÓRIA)
        // =========================
        [NotMapped]
        public decimal TotalCalculado => Itens?.Sum(i => i.Quantidade * i.PrecoUnitario) ?? 0m;
    }
}