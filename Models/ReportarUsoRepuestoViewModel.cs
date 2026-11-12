using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class ReportarUsoRepuestoViewModel
    {
        public int ReparacionId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un repuesto.")]
        public int RepuestoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public int Cantidad { get; set; } = 1;
    }
}
