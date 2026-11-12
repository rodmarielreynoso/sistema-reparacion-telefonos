using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class ReciboPago
    {
        public int Id { get; set; }

        public int PagoId { get; set; }

        [Required]
        [StringLength(30)]
        public string NumeroRecibo { get; set; } = string.Empty;

        [StringLength(30)]
        public string? NumeroFactura { get; set; }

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

        [StringLength(150)]
        public string CorreoCliente { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string CodigoSeguimiento { get; set; } = string.Empty;

        [StringLength(60)]
        public string FormaPago { get; set; } = string.Empty;

        [StringLength(10)]
        public string CodigoMoneda { get; set; } = "DOP";

        public decimal Monto { get; set; }

        public decimal SaldoPendiente { get; set; }

        [StringLength(40)]
        public string EstadoPago { get; set; } = string.Empty;

        public Pago? Pago { get; set; }
    }
}
