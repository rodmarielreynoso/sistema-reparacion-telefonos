using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class FormaPago
    {
        public int Id { get; set; }

        [Required]
        [StringLength(60)]
        public string Nombre { get; set; } = string.Empty;

        public bool Activa { get; set; } = true;

        public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
    }
}
