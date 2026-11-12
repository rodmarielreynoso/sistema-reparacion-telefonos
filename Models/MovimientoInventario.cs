using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class MovimientoInventario
    {
        public int Id { get; set; }

        public int RepuestoId { get; set; }

        public int? ReparacionId { get; set; }

        [Required]
        [StringLength(20)]
        public string Tipo { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int Cantidad { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Now;

        [StringLength(250)]
        public string? Nota { get; set; }

        public string? TecnicoUserId { get; set; }

        public Repuesto? Repuesto { get; set; }

        public Reparacion? Reparacion { get; set; }
    }
}
