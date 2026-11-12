using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sistema_reparacion_telefonos.Models
{
    public class Factura
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        [Required]
        [StringLength(30)]
        public string NumeroFactura { get; set; } = string.Empty;

        public DateTime FechaEmision { get; set; } = DateTime.Now;

        [Required]
        [StringLength(120)]
        public string NombreNegocio { get; set; } = string.Empty;

        [StringLength(300)]
        public string DireccionNegocio { get; set; } = string.Empty;

        [StringLength(30)]
        public string TelefonoNegocio { get; set; } = string.Empty;

        [StringLength(150)]
        public string CorreoNegocio { get; set; } = string.Empty;

        [StringLength(30)]
        public string RncNegocio { get; set; } = string.Empty;

        [StringLength(300)]
        public string? LogotipoNegocioUrl { get; set; }

        [Required]
        [StringLength(120)]
        public string NombreCliente { get; set; } = string.Empty;

        [StringLength(300)]
        public string DireccionCliente { get; set; } = string.Empty;

        [StringLength(30)]
        public string TelefonoCliente { get; set; } = string.Empty;

        [StringLength(150)]
        public string CorreoCliente { get; set; } = string.Empty;

        [StringLength(80)]
        public string MarcaDispositivo { get; set; } = string.Empty;

        [StringLength(120)]
        public string ModeloDispositivo { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string CodigoSeguimiento { get; set; } = string.Empty;

        [StringLength(1000)]
        public string DescripcionReparacion { get; set; } = string.Empty;

        [StringLength(10)]
        public string CodigoMoneda { get; set; } = "DOP";

        public decimal ManoObra { get; set; }

        public decimal Subtotal { get; set; }

        public decimal Descuento { get; set; }

        public decimal TasaImpuesto { get; set; }

        public decimal Impuesto { get; set; }

        public decimal Total { get; set; }

        public Reparacion? Reparacion { get; set; }

        public ICollection<DetalleFactura> Detalles { get; set; }
            = new List<DetalleFactura>();

        [NotMapped]
        public decimal MontoPagado =>
            Reparacion?.Pagos.Sum(p => p.Monto) ?? 0m;

        [NotMapped]
        public decimal SaldoPendiente => Math.Max(Total - MontoPagado, 0m);

        [NotMapped]
        public string EstadoPago =>
            Total > 0 && MontoPagado >= Total
                ? "Pagada"
                : MontoPagado > 0
                    ? "Parcialmente pagada"
                    : "Pendiente de pago";
    }
}
