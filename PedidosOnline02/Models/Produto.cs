using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PedidosOnline02.Models
{
    [Table("produtos")] // nome exato da tabela no PostgreSQL
    public class Produto
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("nome")]
        public string Nome { get; set; } = string.Empty;

        // 🔥 DECIMAL PURO – SEM ROUND – SEM ALTERAR O BANCO
        [Required]
        [Column("preco", TypeName = "numeric")]
        public decimal Preco { get; set; }

        // =========================
        // RELACIONAMENTO
        // =========================
        public List<PedidoItem> PedidoItens { get; set; } = new();
    }
}