using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class TecnicoViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono de WhatsApp es obligatorio.")]
        [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
        [StringLength(30)]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Contrasena { get; set; } = string.Empty;
    }

    public class TecnicoContactoViewModel
    {
        [Required]
        public string TecnicoId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono de WhatsApp es obligatorio.")]
        [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
        [StringLength(30)]
        public string Telefono { get; set; } = string.Empty;
    }

    public class EditarTecnicoViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono de WhatsApp es obligatorio.")]
        [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
        [StringLength(30)]
        public string Telefono { get; set; } = string.Empty;
    }
}
