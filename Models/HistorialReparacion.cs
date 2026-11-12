using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class HistorialReparacion
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        [Required]
        [StringLength(100)]
        public string Estado { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Nota { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Now;

        public string? TecnicoUserId { get; set; }

        public Reparacion? Reparacion { get; set; }
    }
}
