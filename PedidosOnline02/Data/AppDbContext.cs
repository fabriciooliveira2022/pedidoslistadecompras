using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using PedidosOnline02.Models;

namespace PedidosOnline02.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Cliente> Clientes { get; set; } = null!;
        public DbSet<Produto> Produtos { get; set; } = null!;
        public DbSet<Pedido> Pedidos { get; set; } = null!;
        public DbSet<PedidoItem> PedidoItens { get; set; } = null!;
        public DbSet<Usuario> Usuarios { get; set; } = null!;
        public DbSet<Permissao> Permissoes { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 🔹 Forçar nomes de tabelas para minúsculo
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                entity.SetTableName(entity.GetTableName()!.ToLower());

                // 🔹 Forçar nomes de colunas para minúsculo
                foreach (var property in entity.GetProperties())
                {
                    property.SetColumnName(property.GetColumnName(StoreObjectIdentifier.Table(entity.GetTableName()!, null))!.ToLower());
                }
            }

            // 🔹 Mapeamento opcional explícito (continua válido)
            modelBuilder.Entity<Cliente>().ToTable("clientes");
            modelBuilder.Entity<Produto>().ToTable("produtos");
            modelBuilder.Entity<Pedido>().ToTable("pedidos");
            modelBuilder.Entity<PedidoItem>().ToTable("pedidoitens");
            modelBuilder.Entity<Permissao>().ToTable("permissoes");
            // Usuario já mapeado no Model
        }
        public override int SaveChanges()
        {
            CorrigirDateTimes();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            CorrigirDateTimes();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void CorrigirDateTimes()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                foreach (var prop in entry.Properties)
                {
                    // 🔴 IGNORA datas sem fuso (ex: DataNascimento)
                    if (prop.Metadata.GetColumnType() == "timestamp without time zone")
                        continue;

                    if (prop.Metadata.ClrType == typeof(DateTime) &&
                        prop.CurrentValue is DateTime dt &&
                        dt.Kind != DateTimeKind.Utc)
                    {
                        prop.CurrentValue = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                    }

                    if (prop.Metadata.ClrType == typeof(DateTime?) &&
                        prop.CurrentValue is DateTime dtn &&
                        dtn.Kind != DateTimeKind.Utc)
                    {
                        prop.CurrentValue = DateTime.SpecifyKind(dtn, DateTimeKind.Utc);
                    }
                }
            }
        }
    }
 }