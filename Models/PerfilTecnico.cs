using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class PerfilTecnico
    {
        [Key]
        [StringLength(450)]
        public string TecnicoId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Especialidad { get; set; } = string.Empty;

        [Range(0, 60)]
        public int? AniosExperiencia { get; set; }

        [StringLength(1000)]
        public string? Certificaciones { get; set; }

        [StringLength(1000)]
        public string? Biografia { get; set; }

        [StringLength(120)]
        public string? Horario { get; set; }
    }
}
