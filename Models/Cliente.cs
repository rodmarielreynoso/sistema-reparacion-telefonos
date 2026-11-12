using Microsoft.AspNetCore.Identity;

namespace sistema_reparacion_telefonos.Models
{
    public class Cliente
    {
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        public string Correo { get; set; } = string.Empty;

        public string Direccion { get; set; } = string.Empty;

        public string? FotoPerfilUrl { get; set; }

        public string? IdentityUserId { get; set; }

        public string? TecnicoResponsableId { get; set; }

        public IdentityUser? TecnicoResponsable { get; set; }
    }
}
