using PedidosOnline02.Models;
using System.Security.Cryptography;
using System.Text;

namespace PedidosOnline02.Data
{
    public static class DbInitializer
    {
        public static void Seed(AppDbContext context)
        {
            if (context.Usuarios.Any())
                return;

            string Hash(string s)
            {
                using var sha = SHA256.Create();
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));
            }

            var admin = new Usuario
            {
                Nome = "Administrador",
                Email = "admin@admin.com",
                Perfil = "Administrador",
                SenhaHash = Hash("123456")
            };

            context.Usuarios.Add(admin);
            context.SaveChanges();

            context.Permissoes.AddRange(
                new Permissao { UsuarioId = admin.Id, Tela = "Dashboard", PodeVisualizar = true, PodeInserir = true, PodeEditar = true, PodeExcluir = true },
                new Permissao { UsuarioId = admin.Id, Tela = "Pedidos", PodeVisualizar = true, PodeInserir = true, PodeEditar = true, PodeExcluir = true },
                new Permissao { UsuarioId = admin.Id, Tela = "Usuarios", PodeVisualizar = true, PodeInserir = true, PodeEditar = true, PodeExcluir = true },
                new Permissao { UsuarioId = admin.Id, Tela = "Permissoes", PodeVisualizar = true, PodeInserir = true, PodeEditar = true, PodeExcluir = true }
            );

            context.SaveChanges();
        }
    }
}