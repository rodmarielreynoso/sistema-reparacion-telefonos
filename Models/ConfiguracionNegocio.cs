using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class ConfiguracionNegocio
    {
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Nombre { get; set; } = "R&H Reparaciones";

        [StringLength(300)]
        public string Direccion { get; set; } = string.Empty;

        [StringLength(30)]
        public string Telefono { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(150)]
        public string Correo { get; set; } = string.Empty;

        [StringLength(30)]
        public string Rnc { get; set; } = string.Empty;

        [StringLength(300)]
        public string? LogotipoUrl { get; set; }

        [Required]
        [StringLength(12)]
        public string PrefijoFactura { get; set; } = "FAC";

        [Required]
        [StringLength(10)]
        public string CodigoMoneda { get; set; } = "DOP";

        [Range(1, long.MaxValue)]
        public long ProximaFactura { get; set; } = 1;

        [Range(typeof(decimal), "0", "100")]
        public decimal PorcentajeImpuesto { get; set; }
    }
}
