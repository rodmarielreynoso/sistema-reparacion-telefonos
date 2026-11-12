using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace sistema_reparacion_telefonos.Models
{
    public class Reparacion
    {
        public int Id { get; set; }

        public int DispositivoId { get; set; }

        // Código único para que el cliente consulte su reparación
        [StringLength(50)]
        public string CodigoSeguimiento { get; set; } = string.Empty;

        public string Problema { get; set; } = string.Empty;

        public string Diagnostico { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal Precio { get; set; }

        public string Estado { get; set; } = "Recibido";

        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        public DateTime? FechaEntrega { get; set; }

        public Dispositivo? Dispositivo { get; set; }

        public ICollection<Pago> Pagos { get; set; } = new List<Pago>();

        public string? TecnicoResponsableId { get; set; }

        public IdentityUser? TecnicoResponsable { get; set; }

        public ICollection<ReparacionRepuesto> Repuestos { get; set; }
            = new List<ReparacionRepuesto>();

        public ICollection<HistorialReparacion> Historial { get; set; }
            = new List<HistorialReparacion>();

        public Factura? Factura { get; set; }

        public ICollection<NotificacionReparacion> Notificaciones { get; set; }
            = new List<NotificacionReparacion>();

        public ICollection<SolicitudPagoCliente> SolicitudesPago { get; set; }
            = new List<SolicitudPagoCliente>();

        [NotMapped]
        public decimal TotalPagado => Pagos.Sum(p => p.Monto);

        [NotMapped]
        public decimal TotalACobrar => Factura?.Total ?? Precio;

        [NotMapped]
        public decimal SaldoPendiente => Math.Max(TotalACobrar - TotalPagado, 0);

        [NotMapped]
        public string EstadoPago =>
            TotalACobrar > 0 && TotalPagado >= TotalACobrar
                ? "Pagada"
                : TotalPagado > 0
                    ? "Parcialmente pagada"
                    : "Pendiente de pago";
    }
}