using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class CrearReparacionViewModel
    {
        public Reparacion Reparacion { get; set; } = new();

        public List<RepuestoSeleccionadoViewModel> Repuestos { get; set; } = [];
    }

    public class RepuestoSeleccionadoViewModel
    {
        public int RepuestoId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "La cantidad no puede ser negativa.")]
        public int Cantidad { get; set; }
    }
}
