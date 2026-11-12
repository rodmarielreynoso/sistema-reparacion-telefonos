using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class DetalleFactura
    {
        public int Id { get; set; }

        public int FacturaId { get; set; }

        [Required]
        [StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal Total { get; set; }

        public Factura? Factura { get; set; }
    }
}
