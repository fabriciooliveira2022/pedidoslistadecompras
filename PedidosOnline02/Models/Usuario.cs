using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PedidosOnline02.Models
{
    [Table("usuarios")] // tabela exatamente como no banco
    public class Usuario
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("nome")]
        public string Nome { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Column("email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Column("senhahash")]
        public string SenhaHash { get; set; } = string.Empty;

        [Required]
        [Column("perfil")]
        public string Perfil { get; set; } = string.Empty;

        [Column("ativo")]
        public bool Ativo { get; set; } = true;

        // Navegação: permissões do usuário
        public List<Permissao> Permissoes { get; set; } = new();
    }
}