using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class SolicitudPagoViewModel
    {
        public int ReparacionId { get; set; }

        public string CodigoSeguimiento { get; set; } = string.Empty;

        public decimal SaldoDisponible { get; set; }

        public string CodigoMoneda { get; set; } = "DOP";

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Monto { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una forma de pago.")]
        public int FormaPagoId { get; set; }

        [StringLength(100)]
        public string? Referencia { get; set; }

        public IFormFile? Comprobante { get; set; }
    }
}
