using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<IdentityUser, IdentityRole, string>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Tablas del sistema de reparación
        public DbSet<Cliente> Clientes { get; set; }

        public DbSet<Dispositivo> Dispositivos { get; set; }

        public DbSet<Reparacion> Reparaciones { get; set; }

        public DbSet<Pago> Pagos { get; set; }

        public DbSet<FormaPago> FormasPago { get; set; }

        public DbSet<Repuesto> Repuestos { get; set; }

        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }

        public DbSet<ReparacionRepuesto> ReparacionesRepuestos { get; set; }

        public DbSet<HistorialReparacion> HistorialReparaciones { get; set; }

        public DbSet<ConfiguracionNegocio> ConfiguracionNegocio { get; set; }

        public DbSet<Factura> Facturas { get; set; }

        public DbSet<DetalleFactura> DetallesFactura { get; set; }

        public DbSet<ReciboPago> RecibosPago { get; set; }

        public DbSet<NotificacionReparacion> NotificacionesReparacion { get; set; }

        public DbSet<SolicitudPagoCliente> SolicitudesPagoCliente { get; set; }

        public DbSet<PerfilTecnico> PerfilesTecnicos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configuración de las tablas de Identity
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PerfilTecnico>()
                .HasOne<IdentityUser>()
                .WithOne()
                .HasForeignKey<PerfilTecnico>(p => p.TecnicoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Cliente>()
                .Property(c => c.Id)
                .HasColumnName("IdCliente");

            modelBuilder.Entity<Dispositivo>()
                .Property(d => d.Id)
                .HasColumnName("IdDispositivo");

            modelBuilder.Entity<Dispositivo>()
                .Property(d => d.ClienteId)
                .HasColumnName("IdCliente");

            modelBuilder.Entity<Reparacion>()
                .Property(r => r.Id)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<Reparacion>()
                .Property(r => r.DispositivoId)
                .HasColumnName("IdDispositivo");

            modelBuilder.Entity<Reparacion>()
                .Property(r => r.TecnicoResponsableId)
                .HasColumnName("IdTecnicoResponsable");

            modelBuilder.Entity<ConfiguracionNegocio>()
                .Property(c => c.Id)
                .HasColumnName("IdConfiguracionNegocio");

            modelBuilder.Entity<ConfiguracionNegocio>()
                .HasData(new ConfiguracionNegocio { Id = 1 });

            modelBuilder.Entity<ConfiguracionNegocio>()
                .Property(c => c.CodigoMoneda)
                .HasDefaultValue("DOP");

            modelBuilder.Entity<Factura>()
                .Property(f => f.Id)
                .HasColumnName("IdFactura");

            modelBuilder.Entity<Factura>()
                .Property(f => f.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<DetalleFactura>()
                .Property(d => d.Id)
                .HasColumnName("IdDetalleFactura");

            modelBuilder.Entity<DetalleFactura>()
                .Property(d => d.FacturaId)
                .HasColumnName("IdFactura");

            modelBuilder.Entity<ReciboPago>()
                .Property(r => r.Id)
                .HasColumnName("IdReciboPago");

            modelBuilder.Entity<ReciboPago>()
                .Property(r => r.PagoId)
                .HasColumnName("IdPago");

            modelBuilder.Entity<NotificacionReparacion>()
                .Property(n => n.Id)
                .HasColumnName("IdNotificacionReparacion");

            modelBuilder.Entity<NotificacionReparacion>()
                .Property(n => n.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.Id)
                .HasColumnName("IdSolicitudPagoCliente");

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.FormaPagoId)
                .HasColumnName("IdFormaPago");

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.PagoId)
                .HasColumnName("IdPago");

            modelBuilder.Entity<Factura>()
                .HasIndex(f => f.NumeroFactura)
                .IsUnique();

            modelBuilder.Entity<Factura>()
                .HasIndex(f => f.ReparacionId)
                .IsUnique();

            modelBuilder.Entity<Factura>()
                .HasOne(f => f.Reparacion)
                .WithOne(r => r.Factura)
                .HasForeignKey<Factura>(f => f.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DetalleFactura>()
                .HasOne(d => d.Factura)
                .WithMany(f => f.Detalles)
                .HasForeignKey(d => d.FacturaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ReciboPago>()
                .HasIndex(r => r.NumeroRecibo)
                .IsUnique();

            modelBuilder.Entity<ReciboPago>()
                .HasIndex(r => r.PagoId)
                .IsUnique();

            modelBuilder.Entity<ReciboPago>()
                .HasOne(r => r.Pago)
                .WithOne(p => p.Recibo)
                .HasForeignKey<ReciboPago>(r => r.PagoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<NotificacionReparacion>()
                .HasOne(n => n.Reparacion)
                .WithMany(r => r.Notificaciones)
                .HasForeignKey(n => n.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.Monto)
                .HasPrecision(18, 2);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.ClienteUserId)
                .HasMaxLength(450);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .Property(s => s.TecnicoUserId)
                .HasMaxLength(450);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasOne(s => s.Reparacion)
                .WithMany(r => r.SolicitudesPago)
                .HasForeignKey(s => s.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasOne(s => s.FormaPago)
                .WithMany()
                .HasForeignKey(s => s.FormaPagoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasOne(s => s.Pago)
                .WithMany()
                .HasForeignKey(s => s.PagoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasOne(s => s.ClienteUsuario)
                .WithMany()
                .HasForeignKey(s => s.ClienteUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasOne(s => s.TecnicoUsuario)
                .WithMany()
                .HasForeignKey(s => s.TecnicoUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasIndex(s => new { s.ReparacionId, s.Estado });

            modelBuilder.Entity<SolicitudPagoCliente>()
                .HasIndex(s => s.PagoId)
                .IsUnique()
                .HasFilter("[IdPago] IS NOT NULL");

            modelBuilder.Entity<Factura>()
                .Property(f => f.ManoObra).HasPrecision(18, 2);
            modelBuilder.Entity<Factura>()
                .Property(f => f.Subtotal).HasPrecision(18, 2);
            modelBuilder.Entity<Factura>()
                .Property(f => f.Descuento).HasPrecision(18, 2);
            modelBuilder.Entity<Factura>()
                .Property(f => f.TasaImpuesto).HasPrecision(5, 2);
            modelBuilder.Entity<Factura>()
                .Property(f => f.Impuesto).HasPrecision(18, 2);
            modelBuilder.Entity<Factura>()
                .Property(f => f.Total).HasPrecision(18, 2);
            modelBuilder.Entity<DetalleFactura>()
                .Property(d => d.PrecioUnitario).HasPrecision(18, 2);
            modelBuilder.Entity<DetalleFactura>()
                .Property(d => d.Total).HasPrecision(18, 2);
            modelBuilder.Entity<ReciboPago>()
                .Property(r => r.Monto).HasPrecision(18, 2);
            modelBuilder.Entity<ReciboPago>()
                .Property(r => r.SaldoPendiente).HasPrecision(18, 2);

            modelBuilder.Entity<Factura>()
                .Property(f => f.CodigoMoneda)
                .HasDefaultValue("DOP");

            modelBuilder.Entity<Pago>()
                .Property(p => p.Id)
                .HasColumnName("IdPago");

            modelBuilder.Entity<Pago>()
                .Property(p => p.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<FormaPago>()
                .Property(f => f.Id)
                .HasColumnName("IdFormaPago");

            modelBuilder.Entity<Pago>()
                .Property(p => p.FormaPagoId)
                .HasColumnName("IdFormaPago");

            modelBuilder.Entity<Pago>()
                .Property(p => p.Monto)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Repuesto>()
                .Property(r => r.Id)
                .HasColumnName("IdRepuesto");

            modelBuilder.Entity<MovimientoInventario>()
                .Property(m => m.Id)
                .HasColumnName("IdMovimientoInventario");

            modelBuilder.Entity<MovimientoInventario>()
                .Property(m => m.RepuestoId)
                .HasColumnName("IdRepuesto");

            modelBuilder.Entity<MovimientoInventario>()
                .Property(m => m.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<ReparacionRepuesto>()
                .Property(r => r.Id)
                .HasColumnName("IdReparacionRepuesto");

            modelBuilder.Entity<ReparacionRepuesto>()
                .Property(r => r.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<ReparacionRepuesto>()
                .Property(r => r.RepuestoId)
                .HasColumnName("IdRepuesto");

            modelBuilder.Entity<HistorialReparacion>()
                .Property(h => h.Id)
                .HasColumnName("IdHistorialReparacion");

            modelBuilder.Entity<HistorialReparacion>()
                .Property(h => h.ReparacionId)
                .HasColumnName("IdReparacion");

            modelBuilder.Entity<Repuesto>()
                .Property(r => r.PrecioCompra)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Repuesto>()
                .Property(r => r.PrecioVenta)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ReparacionRepuesto>()
                .Property(r => r.PrecioUnitario)
                .HasPrecision(18, 2);

            modelBuilder.Entity<ConfiguracionNegocio>()
                .Property(c => c.PorcentajeImpuesto)
                .HasPrecision(5, 2);

            modelBuilder.Entity<Repuesto>()
                .HasIndex(r => r.Codigo)
                .IsUnique();

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(m => m.TecnicoUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Repuesto)
                .WithMany(r => r.Movimientos)
                .HasForeignKey(m => m.RepuestoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Reparacion)
                .WithMany()
                .HasForeignKey(m => m.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ReparacionRepuesto>()
                .HasOne(r => r.Reparacion)
                .WithMany(r => r.Repuestos)
                .HasForeignKey(r => r.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ReparacionRepuesto>()
                .HasOne(r => r.Repuesto)
                .WithMany(r => r.Reparaciones)
                .HasForeignKey(r => r.RepuestoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ReparacionRepuesto>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(r => r.TecnicoUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<HistorialReparacion>()
                .HasOne(h => h.Reparacion)
                .WithMany(r => r.Historial)
                .HasForeignKey(h => h.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HistorialReparacion>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(h => h.TecnicoUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Reparacion>()
                .HasOne(r => r.TecnicoResponsable)
                .WithMany()
                .HasForeignKey(r => r.TecnicoResponsableId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<FormaPago>()
                .HasIndex(f => f.Nombre)
                .IsUnique();

            modelBuilder.Entity<Pago>()
                .HasIndex(p => new { p.ReparacionId, p.FechaPago });

            modelBuilder.Entity<Pago>()
                .HasOne(p => p.Reparacion)
                .WithMany(r => r.Pagos)
                .HasForeignKey(p => p.ReparacionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Pago>()
                .HasOne(p => p.FormaPago)
                .WithMany(f => f.Pagos)
                .HasForeignKey(p => p.FormaPagoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FormaPago>().HasData(
                new FormaPago { Id = 1, Nombre = "Efectivo", Activa = true },
                new FormaPago { Id = 2, Nombre = "Transferencia bancaria", Activa = true },
                new FormaPago { Id = 3, Nombre = "Tarjeta de crédito o débito", Activa = true },
                new FormaPago { Id = 4, Nombre = "Tarjeta de crédito", Activa = false },
                new FormaPago { Id = 5, Nombre = "Otro", Activa = false });

            // Relación opcional entre clientes e Identity.
            modelBuilder.Entity<Cliente>()
                .Property(c => c.IdentityUserId)
                .HasMaxLength(450);

            modelBuilder.Entity<Cliente>()
                .Property(c => c.FotoPerfilUrl)
                .HasMaxLength(300);

            modelBuilder.Entity<Cliente>()
                .Property(c => c.TecnicoResponsableId)
                .HasMaxLength(450)
                .HasColumnName("IdTecnicoResponsable");

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.IdentityUserId)
                .IsUnique()
                .HasFilter("[IdentityUserId] IS NOT NULL");

            modelBuilder.Entity<Cliente>()
                .HasOne<IdentityUser>()
                .WithOne()
                .HasForeignKey<Cliente>(c => c.IdentityUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Cliente>()
                .HasOne(c => c.TecnicoResponsable)
                .WithMany()
                .HasForeignKey(c => c.TecnicoResponsableId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configuración del precio de las reparaciones
            modelBuilder.Entity<Reparacion>()
                .Property(r => r.Precio)
                .HasPrecision(18, 2);

            // Configuración del código de seguimiento
            modelBuilder.Entity<Reparacion>()
                .Property(r => r.CodigoSeguimiento)
                .HasMaxLength(50)
                .IsRequired();

            // Cada reparación debe tener un código único
            modelBuilder.Entity<Reparacion>()
                .HasIndex(r => r.CodigoSeguimiento)
                .IsUnique();
        }
    }
}