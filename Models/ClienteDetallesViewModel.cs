namespace sistema_reparacion_telefonos.Models
{
    public class ClienteDetallesViewModel
    {
        public Cliente Cliente { get; set; } = new();

        public List<ReciboPago> Recibos { get; set; } = new();
    }
}
