using Microsoft.EntityFrameworkCore;

namespace PulperiaElBuenPastor.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<MovimientosInventario> MovimientosInventarios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<DetalleVentas> DetalleVentas { get; set; }
        public DbSet<Auditoria> Auditorias { get; set; }
        public DbSet<PagosFiado> PagosFiados { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles");
                entity.HasKey(e => e.RoleId);
                entity.Property(e => e.RoleId).HasColumnName("rol_id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
            });

            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.ToTable("Usuarios");
                entity.HasKey(e => e.UsuarioId);

                entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
                entity.Property(e => e.Usuario1).HasColumnName("usuario");
                entity.Property(e => e.ClaveHash).HasColumnName("clave_hash");
                entity.Property(e => e.RolId).HasColumnName("rol_id");
                entity.Property(e => e.Estado).HasColumnName("estado");

                entity.HasOne(e => e.Rol)
                      .WithMany(r => r.Usuarios)
                      .HasForeignKey(e => e.RolId);
            });

            modelBuilder.Entity<Cliente>(entity =>
            {
                entity.ToTable("Clientes");
                entity.HasKey(e => e.ClienteId);
                entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
            });

            modelBuilder.Entity<Categoria>(entity =>
            {
                entity.ToTable("Categorias");
                entity.HasKey(e => e.CategoriaId);
                entity.Property(e => e.CategoriaId).HasColumnName("categoria_id");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
            });

            modelBuilder.Entity<Producto>(entity =>
            {
                entity.ToTable("Productos");
                entity.HasKey(e => e.ProductoId);

                entity.Property(e => e.ProductoId).HasColumnName("producto_id");
                entity.Property(e => e.Codigo).HasColumnName("codigo");
                entity.Property(e => e.Nombre).HasColumnName("nombre");
                entity.Property(e => e.Unidad).HasColumnName("unidad");
                entity.Property(e => e.Costo).HasColumnName("costo").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Precio).HasColumnName("precio").HasColumnType("decimal(10,2)");
                entity.Property(e => e.StockMinimo).HasColumnName("stock_minimo").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Existencia).HasColumnName("existencia").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Estado).HasColumnName("estado");
                entity.Property(e => e.CategoriaId).HasColumnName("categoria_id");

                entity.HasOne(e => e.Categoria)
                      .WithMany(c => c.Productos)
                      .HasForeignKey(e => e.CategoriaId);
            });

            modelBuilder.Entity<MovimientosInventario>(entity =>
            {
                entity.ToTable("Movimientos_Inventario");
                entity.HasKey(e => e.MovimientoId);

                entity.Property(e => e.MovimientoId).HasColumnName("movimiento_id");
                entity.Property(e => e.ProductoId).HasColumnName("producto_id");
                entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
                entity.Property(e => e.TipoMovimiento).HasColumnName("tipo_movimiento");
                entity.Property(e => e.Cantidad).HasColumnName("cantidad").HasColumnType("decimal(18,2)");
                entity.Property(e => e.Motivo).HasColumnName("motivo");
                entity.Property(e => e.Fecha).HasColumnName("fecha");

                entity.HasOne(e => e.Producto)
                      .WithMany()
                      .HasForeignKey(e => e.ProductoId);

                entity.HasOne(e => e.Usuario)
                      .WithMany()
                      .HasForeignKey(e => e.UsuarioId);
            });

            modelBuilder.Entity<Venta>(entity =>
            {
                entity.ToTable("Ventas");
                entity.HasKey(e => e.VentaId);

                entity.Property(e => e.VentaId).HasColumnName("venta_id");
                entity.Property(e => e.Fecha).HasColumnName("fecha");
                entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
                entity.Property(e => e.ClienteId).HasColumnName("cliente_id");
                entity.Property(e => e.ModalidadPago).HasColumnName("modalidad_pago");
                entity.Property(e => e.Total).HasColumnName("total").HasColumnType("decimal(10,2)");
                entity.Property(e => e.SaldoPendiente).HasColumnName("saldo_pendiente").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Estado).HasColumnName("estado");
                entity.Property(e => e.MotivoAnulacion).HasColumnName("motivo_anulacion");
                entity.Property(e => e.UsuarioAnulacionId).HasColumnName("usuario_anulacion_id");

                entity.HasOne(e => e.Usuario)
                      .WithMany()
                      .HasForeignKey(e => e.UsuarioId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Cliente)
                      .WithMany()
                      .HasForeignKey(e => e.ClienteId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.UsuarioAnulacion)
                      .WithMany()
                      .HasForeignKey(e => e.UsuarioAnulacionId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DetalleVentas>(entity =>
            {
                entity.ToTable("Detalle_Venta");
                entity.HasKey(e => e.DetalleId);

                entity.Property(e => e.DetalleId).HasColumnName("detalle_id");
                entity.Property(e => e.VentaId).HasColumnName("venta_id");
                entity.Property(e => e.ProductoId).HasColumnName("producto_id");
                entity.Property(e => e.Cantidad).HasColumnName("cantidad").HasColumnType("decimal(10,2)");
                entity.Property(e => e.PrecioAplicado).HasColumnName("precio_aplicado").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Descuento).HasColumnName("descuento").HasColumnType("decimal(10,2)");
                entity.Property(e => e.Subtotal).HasColumnName("subtotal").HasColumnType("decimal(10,2)");

                entity.HasOne(e => e.Venta)
                      .WithMany(v => v.Detalles)
                      .HasForeignKey(e => e.VentaId);

                entity.HasOne(e => e.Producto)
                      .WithMany()
                      .HasForeignKey(e => e.ProductoId);
            });

            modelBuilder.Entity<Auditoria>(entity =>
            {
                entity.HasKey(e => e.AuditoriaId);

                entity.HasOne(e => e.Usuario)
                      .WithMany()
                      .HasForeignKey(e => e.UsuarioId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<PagosFiado>(entity =>
            {
                entity.HasKey(e => e.PagoId);
            });
        }
    }
}