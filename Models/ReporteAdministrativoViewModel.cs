namespace sistema_reparacion_telefonos.Models
{
    public class ReporteAdministrativoViewModel
    {
        public DateTime Desde { get; set; }

        public DateTime Hasta { get; set; }

        public decimal IngresosPeriodo { get; set; }

        public decimal SaldosPendientes { get; set; }

        public int ReparacionesPendientes { get; set; }

        public int ClientesTotal { get; set; }

        public int DispositivosTotal { get; set; }

        public int ReparacionesTotal { get; set; }

        public int PagosTotal { get; set; }

        public int RecibosTotal { get; set; }

        public int RepuestosTotal { get; set; }

        public int RepuestosStockBajo { get; set; }

        public int ConsumosRegistrados { get; set; }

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
