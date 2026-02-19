using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PedidosOnline02.Models
{
    [Table("permissoes")] // nome da tabela exatamente como está no banco
    public class Permissao
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("usuarioid")]
        public int UsuarioId { get; set; }

        [Column("tela")]
        public string Tela { get; set; } = string.Empty; // Pedidos, Clientes, Produtos, Dashboard

        [Column("podevisualizar")]
        public bool PodeVisualizar { get; set; }

        [Column("podeinserir")]
        public bool PodeInserir { get; set; }

        [Column("podeeditar")]
        public bool PodeEditar { get; set; }

        [Column("podeexcluir")]
        public bool PodeExcluir { get; set; }

        // navegação
        [ForeignKey("UsuarioId")]
        public Usuario Usuario { get; set; } = null!;
    }
}