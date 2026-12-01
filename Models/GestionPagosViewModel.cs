namespace sistema_reparacion_telefonos.Models
{
    public class GestionPagosViewModel
    {
        public List<Pago> Pagos { get; set; } = new();

        public List<SolicitudPagoCliente> Solicitudes { get; set; } = new();

        public List<ReciboPago> Recibos { get; set; } = new();
    }
}
