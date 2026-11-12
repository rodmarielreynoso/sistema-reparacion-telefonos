using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class Repuesto
    {
        public int Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal PrecioCompra { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal PrecioVenta { get; set; }

        [Range(0, int.MaxValue)]
        public int CantidadDisponible { get; set; }

        [Range(0, int.MaxValue)]
        public int StockMinimo { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<MovimientoInventario> Movimientos { get; set; }
            = new List<MovimientoInventario>();

        public ICollection<ReparacionRepuesto> Reparaciones { get; set; }
            = new List<ReparacionRepuesto>();
    }
}
