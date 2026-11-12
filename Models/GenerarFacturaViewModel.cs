using System.ComponentModel.DataAnnotations;

namespace sistema_reparacion_telefonos.Models
{
    public class GenerarFacturaViewModel
    {
        public int ReparacionId { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal Descuento { get; set; }

        public string CodigoSeguimiento { get; set; } = string.Empty;

        public string NombreCliente { get; set; } = string.Empty;

        public string TelefonoCliente { get; set; } = string.Empty;

        public string CorreoCliente { get; set; } = string.Empty;

        public string DireccionCliente { get; set; } = string.Empty;

        public string MarcaDispositivo { get; set; } = string.Empty;

        public string ModeloDispositivo { get; set; } = string.Empty;

        public string DescripcionReparacion { get; set; } = string.Empty;

        public decimal ManoObra { get; set; }

        public decimal Subtotal { get; set; }

        public decimal TasaImpuesto { get; set; }

        public decimal Impuesto { get; set; }

        public decimal Total { get; set; }

        public decimal MontoPagado { get; set; }

        public decimal SaldoPendiente { get; set; }

        public string CodigoMoneda { get; set; } = "DOP";

        public List<DetalleFacturaPreviewViewModel> Detalles { get; set; } = new();
    }

    public class DetalleFacturaPreviewViewModel
    {
        public string Descripcion { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal Total { get; set; }
    }
}
