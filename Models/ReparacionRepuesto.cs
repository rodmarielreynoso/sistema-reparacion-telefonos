using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class ReparacionRepuesto
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        public int RepuestoId { get; set; }

        [Range(1, int.MaxValue)]
        public int Cantidad { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal PrecioUnitario { get; set; }

        public DateTime FechaUso { get; set; } = DateTime.Now;

        public string? TecnicoUserId { get; set; }

        public Reparacion? Reparacion { get; set; }

        public Repuesto? Repuesto { get; set; }
    }
}
