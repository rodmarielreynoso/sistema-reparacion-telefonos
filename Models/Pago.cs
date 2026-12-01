using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class Pago
    {
        public int Id { get; set; }

        public int ReparacionId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Monto { get; set; }

        public DateTime FechaPago { get; set; } = DateTime.Now;

        public int FormaPagoId { get; set; }

        [StringLength(100)]
        public string? ComprobanteArchivo { get; set; }

        public Reparacion? Reparacion { get; set; }

        public FormaPago? FormaPago { get; set; }

        public ReciboPago? Recibo { get; set; }
    }
}
