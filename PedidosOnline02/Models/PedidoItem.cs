using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PedidosOnline02.Models
{
    [Table("pedidoitens")] // nome exato da tabela no banco
    public class PedidoItem
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        // =========================
        // RELACIONAMENTO COM PEDIDO
        // =========================
        [Required]
        [Column("pedidoid")]
        public int PedidoId { get; set; }

        [ForeignKey(nameof(PedidoId))]
        public Pedido Pedido { get; set; } = null!;

        // =========================
        // RELACIONAMENTO COM PRODUTO
        // =========================
        [Required]
        [Column("produtoid")]
        public int ProdutoId { get; set; }

        [ForeignKey(nameof(ProdutoId))]
        public Produto Produto { get; set; } = null!;

        // =========================
        // DADOS DO ITEM
        // =========================
        [Required]
        [Column("quantidade")]
        public int Quantidade { get; set; }

        // 🔥 DECIMAL REAL — SEM ROUND — SEM DOUBLE
        [Required]
        [Column("precounitario", TypeName = "numeric")]
        public decimal PrecoUnitario { get; set; }

        // =========================
        // TOTAL CALCULADO (NÃO MAPEADO)
        // =========================
        [NotMapped]
        public decimal Total => Quantidade * PrecoUnitario;
    }
}