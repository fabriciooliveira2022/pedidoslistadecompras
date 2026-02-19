using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PedidosOnline02.Models
{
    [Table("clientes")]
    public class Cliente
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("nome")]
        public string Nome { get; set; } = string.Empty;

        [Column("cpf")]
        [StringLength(14)]
        public string? Cpf { get; set; } // 🔹 NULL permitido

        [Required]
        [Column("sexo")]
        public string Sexo { get; set; } = string.Empty;

        // 🔹 DATA CIVIL – sem UTC, sem conversão
        [Required]
        [Column("datanascimento", TypeName = "timestamp without time zone")]
        public DateTime DataNascimento { get; set; }

        [Required]
        [Column("endereco")]
        public string Endereco { get; set; } = string.Empty;

        [Required]
        [Column("cidade")]
        public string Cidade { get; set; } = string.Empty;

        [Required]
        [Column("estado")]
        public string Estado { get; set; } = string.Empty;

        [Required]
        [Column("telefone")]
        public string Telefone { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Column("email")]
        public string Email { get; set; } = string.Empty;

        // Navegação
        public List<Pedido> Pedidos { get; set; } = new();
    }
}