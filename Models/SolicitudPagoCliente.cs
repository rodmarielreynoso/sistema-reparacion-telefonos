using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace sistema_reparacion_telefonos.Models
{
    public class SolicitudPagoCliente
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        public int FormaPagoId { get; set; }

        public int? PagoId { get; set; }

        [Required]
        [StringLength(450)]
        public string ClienteUserId { get; set; } = string.Empty;

        [StringLength(450)]
        public string? TecnicoUserId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Monto { get; set; }

        [StringLength(100)]
        public string? Referencia { get; set; }

        [StringLength(100)]
        public string? ComprobanteArchivo { get; set; }

        [Required]
        [StringLength(20)]
        public string Estado { get; set; } = "Pendiente";

        [StringLength(500)]
        public string? NotaRevision { get; set; }

        public DateTime FechaSolicitud { get; set; } = DateTime.Now;

        public DateTime? FechaRevision { get; set; }

        public Reparacion? Reparacion { get; set; }

        public FormaPago? FormaPago { get; set; }

        public Pago? Pago { get; set; }

        public IdentityUser? ClienteUsuario { get; set; }

        public IdentityUser? TecnicoUsuario { get; set; }
    }
}
