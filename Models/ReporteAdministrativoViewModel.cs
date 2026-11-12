namespace sistema_reparacion_telefonos.Models
{
    public class ReporteAdministrativoViewModel
    {
        public DateTime Desde { get; set; }

        public DateTime Hasta { get; set; }

        public decimal IngresosPeriodo { get; set; }

        public decimal SaldosPendientes { get; set; }

        public int ReparacionesPendientes { get; set; }

        public List<IngresoDiarioViewModel> IngresosDiarios { get; set; } = new();

        public List<ReparacionesTecnicoViewModel> PorTecnico { get; set; } = new();

    }

    public class IngresoDiarioViewModel
    {
        public DateTime Fecha { get; set; }

        public decimal Total { get; set; }

        public int CantidadPagos { get; set; }
    }

    public class ReparacionesTecnicoViewModel
    {
        public string TecnicoId { get; set; } = string.Empty;

        public string TecnicoCorreo { get; set; } = string.Empty;

        public int TotalReparaciones { get; set; }
    }
}
