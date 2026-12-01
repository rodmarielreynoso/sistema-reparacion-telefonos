using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class EditarPerfilTecnicoViewModel
    {
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono de WhatsApp es obligatorio.")]
        [Phone(ErrorMessage = "Introduce un número de teléfono válido.")]
        [StringLength(30)]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "La especialidad es obligatoria.")]
        [StringLength(100)]
        public string Especialidad { get; set; } = string.Empty;

        [Range(0, 60, ErrorMessage = "La experiencia debe estar entre 0 y 60 años.")]
        [Display(Name = "Años de experiencia")]
        public int? AniosExperiencia { get; set; }

        [StringLength(1000)]
        [Display(Name = "Certificaciones o cursos")]
        public string? Certificaciones { get; set; }

        [StringLength(1000)]
        [Display(Name = "Descripción profesional")]
        public string? Biografia { get; set; }

        [StringLength(120)]
        [Display(Name = "Horario de trabajo")]
        public string? Horario { get; set; }
    }
}
