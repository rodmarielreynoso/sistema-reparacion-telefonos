using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class EstadoReparacionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Selecciona un estado.")]
        public string Estado { get; set; } = string.Empty;
    }
}
