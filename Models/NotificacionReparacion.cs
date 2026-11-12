using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class NotificacionReparacion
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        [Required]
        [StringLength(100)]
        public string Asunto { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Mensaje { get; set; } = string.Empty;

        [StringLength(150)]
        public string Destinatario { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        public string EstadoEnvio { get; set; } = "Pendiente";

        [StringLength(500)]
        public string? ErrorEnvio { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        public DateTime? FechaEnvio { get; set; }

        public Reparacion? Reparacion { get; set; }
    }
}
