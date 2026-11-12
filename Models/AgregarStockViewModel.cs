using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class AgregarStockViewModel
    {
        public int RepuestoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public int Cantidad { get; set; }

        [StringLength(250)]
        public string? Nota { get; set; }
    }
}
