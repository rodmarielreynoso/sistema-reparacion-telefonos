using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReportesController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta)
        {
            var fin = hasta?.Date ?? DateTime.Today;
            var inicio = desde?.Date ?? fin.AddDays(-29);
            if (inicio > fin)
            {
                ModelState.AddModelError(string.Empty, "La fecha inicial debe ser anterior a la fecha final.");
                inicio = fin;
            }

            var finExclusivo = fin.AddDays(1);
            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.FechaPago >= inicio && p.FechaPago < finExclusivo)
                .Select(p => new { p.FechaPago, p.Monto })
                .ToListAsync();

            var pendientePorReparacion = await _context.Reparaciones
                .AsNoTracking()
                .Select(r => new
                {
                    r.Precio,
                    Pagado = r.Pagos.Sum(p => (decimal?)p.Monto) ?? 0m
                })
                .ToListAsync();

            var asignaciones = await _context.Reparaciones
                .AsNoTracking()
                .Where(r => r.TecnicoResponsableId != null)
                .GroupBy(r => r.TecnicoResponsableId!)
                .Select(g => new { TecnicoId = g.Key, Total = g.Count() })
                .ToListAsync();

            var usuarios = await _userManager.GetUsersInRoleAsync("Tecnico");
            var correos = usuarios.ToDictionary(u => u.Id, u => u.Email ?? u.UserName ?? "Técnico");
            var model = new ReporteAdministrativoViewModel
            {
                Desde = inicio,
                Hasta = fin,
                IngresosPeriodo = pagos.Sum(p => p.Monto),
                SaldosPendientes = pendientePorReparacion.Sum(r =>
                    Math.Max(r.Precio - r.Pagado, 0m)),
                ReparacionesPendientes = await _context.Reparaciones
                    .CountAsync(r => r.Estado != "Reparado"),
                ClientesTotal = await _context.Clientes.CountAsync(),
                DispositivosTotal = await _context.Dispositivos.CountAsync(),
                ReparacionesTotal = await _context.Reparaciones.CountAsync(),
                PagosTotal = await _context.Pagos.CountAsync(),
                RecibosTotal = await _context.RecibosPago.CountAsync(),
                RepuestosTotal = await _context.Repuestos.CountAsync(),
                RepuestosStockBajo = await _context.Repuestos
                    .CountAsync(r => r.CantidadDisponible <= r.StockMinimo),
                ConsumosRegistrados = await _context.ReparacionesRepuestos.CountAsync(),
                IngresosDiarios = pagos
                    .GroupBy(p => p.FechaPago.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => new IngresoDiarioViewModel
                    {
                        Fecha = g.Key,
                        Total = g.Sum(p => p.Monto),
                        CantidadPagos = g.Count()
                    })
                    .ToList(),
                PorTecnico = asignaciones
                    .Select(a => new ReparacionesTecnicoViewModel
                    {
                        TecnicoId = a.TecnicoId,
                        TecnicoCorreo = correos.TryGetValue(a.TecnicoId, out var correo)
                            ? correo
                            : "Técnico no disponible",
                        TotalReparaciones = a.Total
                    })
                    .OrderByDescending(a => a.TotalReparaciones)
                    .ToList()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportarPagos(DateTime desde, DateTime hasta)
        {
            if (desde.Date > hasta.Date)
            {
                return BadRequest("La fecha inicial debe ser anterior a la fecha final.");
            }

            var finExclusivo = hasta.Date.AddDays(1);
            var pagos = await _context.Pagos
                .AsNoTracking()
                .Where(p => p.FechaPago >= desde.Date && p.FechaPago < finExclusivo)
                .Include(p => p.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .Include(p => p.FormaPago)
                .OrderBy(p => p.FechaPago)
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine("Fecha;Código reparación;Cliente;Forma de pago;Monto");
            foreach (var pago in pagos)
            {
                builder.Append(Csv(pago.FechaPago.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))).Append(';')
                    .Append(Csv(pago.Reparacion?.CodigoSeguimiento)).Append(';')
                    .Append(Csv(pago.Reparacion?.Dispositivo?.Cliente?.Nombre)).Append(';')
                    .Append(Csv(pago.FormaPago?.Nombre)).Append(';')
                    .AppendLine(pago.Monto.ToString("0.00", CultureInfo.InvariantCulture));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(
                Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", "pagos.csv");
        }

        private static string Csv(string? value)
        {
            var text = value ?? string.Empty;
            if (text.Length > 0 && "=+-@".Contains(text[0]))
            {
                text = "'" + text;
            }

            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
